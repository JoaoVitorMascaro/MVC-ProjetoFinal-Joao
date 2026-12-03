using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ProjetoFinal.Services
{
    public class ApiService
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _contexto;

        public ApiService(HttpClient httpClient, IHttpContextAccessor contexto)
        {
            _httpClient = httpClient;
            _contexto = contexto;
        }

        // Cada requisição usa o token do usuário que está navegando (guardado no cookie de login dele).
        // Visitante não envia token: só consegue acessar as rotas públicas da API.
        private string? TokenDoUsuario =>
            _contexto.HttpContext?.User.FindFirst(ApiSessao.ClaimToken)?.Value;

        private async Task<HttpResponseMessage> EnviarAsync(
            HttpMethod metodo, string endpoint, object? dados = null, string? token = null)
        {
            using var requisicao = new HttpRequestMessage(metodo, endpoint);

            token ??= TokenDoUsuario;
            if (!string.IsNullOrEmpty(token))
            {
                requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (dados != null)
            {
                requisicao.Content = JsonContent.Create(dados, dados.GetType(), options: Json);
            }

            HttpResponseMessage resposta;
            try
            {
                resposta = await _httpClient.SendAsync(requisicao);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new ApiException(503,
                    "Não foi possível falar com a API. Verifique se ela está em execução.");
            }

            if (!resposta.IsSuccessStatusCode)
            {
                using (resposta)
                {
                    throw new ApiException((int)resposta.StatusCode, await LerMensagemAsync(resposta));
                }
            }

            return resposta;
        }

        // A API devolve ProblemDetails: "errors" (validação) ou "detail" (regra de negócio)
        private static async Task<string> LerMensagemAsync(HttpResponseMessage resposta)
        {
            try
            {
                using var documento = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
                var raiz = documento.RootElement;

                if (raiz.TryGetProperty("errors", out var erros) && erros.ValueKind == JsonValueKind.Object)
                {
                    var mensagens = erros.EnumerateObject()
                        .SelectMany(campo => campo.Value.EnumerateArray())
                        .Select(m => m.GetString());
                    return string.Join(" ", mensagens);
                }

                if (raiz.TryGetProperty("detail", out var detalhe) && detalhe.GetString() is { Length: > 0 } texto)
                {
                    return texto;
                }
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException)
            {
                // resposta sem corpo JSON: usa a mensagem padrão abaixo
            }

            return resposta.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Sua sessão expirou. Entre novamente.",
                HttpStatusCode.Forbidden => "Você não tem permissão para essa operação.",
                HttpStatusCode.NotFound => "Registro não encontrado.",
                HttpStatusCode.TooManyRequests => "Muitas tentativas. Aguarde um minuto e tente de novo.",
                _ => "A API não conseguiu concluir a operação."
            };
        }

        private static async Task<T?> LerAsync<T>(HttpResponseMessage resposta)
        {
            if (resposta.StatusCode == HttpStatusCode.NoContent || resposta.Content.Headers.ContentLength == 0)
            {
                return default;
            }

            return await resposta.Content.ReadFromJsonAsync<T>(Json);
        }

        public async Task<T?> GetAsync<T>(string endpoint, string? token = null)
        {
            using var resposta = await EnviarAsync(HttpMethod.Get, endpoint, token: token);
            return await LerAsync<T>(resposta);
        }

        public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest dados)
        {
            using var resposta = await EnviarAsync(HttpMethod.Post, endpoint, dados);
            return await LerAsync<TResponse>(resposta);
        }

        public async Task PostAsync(string endpoint, object? dados = null)
        {
            using var resposta = await EnviarAsync(HttpMethod.Post, endpoint, dados);
        }

        public async Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest dados)
        {
            using var resposta = await EnviarAsync(HttpMethod.Put, endpoint, dados);
            return await LerAsync<TResponse>(resposta);
        }

        public async Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest dados)
        {
            using var resposta = await EnviarAsync(HttpMethod.Patch, endpoint, dados);
            return await LerAsync<TResponse>(resposta);
        }

        public async Task DeleteAsync(string endpoint)
        {
            using var resposta = await EnviarAsync(HttpMethod.Delete, endpoint);
        }
    }
}
