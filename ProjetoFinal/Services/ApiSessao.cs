using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using ProjetoFinal.Models;

namespace ProjetoFinal.Services
{
    // Liga a conta do Identity (MVC) ao usuário da API:
    // o CPF fica salvo como claim no Identity e o token JWT vai no cookie de login de cada pessoa.
    public class ApiSessao
    {
        public const string ClaimToken = "api_token";
        public const string ClaimCpf = "api_cpf";

        private readonly ApiService _api;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;

        public ApiSessao(
            ApiService api,
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager)
        {
            _api = api;
            _signInManager = signInManager;
            _userManager = userManager;
        }

        public static string SoDigitos(string? texto) =>
            new((texto ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

        public async Task<LoginApiResposta> LoginApiAsync(string cpf, string senha)
        {
            var resposta = await _api.PostAsync<object, LoginApiResposta>(
                "Auth/login", new { CPF = cpf, Senha = senha });

            return resposta ?? throw new ApiException(502, "A API não retornou um token.");
        }

        public async Task<UsuarioAdminDTO> BuscarUsuarioAsync(string token)
        {
            var usuario = await _api.GetAsync<UsuarioAdminDTO>("Usuarios/me", token);
            return usuario ?? throw new ApiException(502, "A API não retornou o usuário.");
        }

        public async Task EntrarAsync(IdentityUser conta, LoginApiResposta login, bool lembrar)
        {
            var usuario = await BuscarUsuarioAsync(login.Token);
            var claims = new List<Claim> { new(ClaimToken, login.Token) };

            // quem decide se é administrador é a API
            if (usuario.Cargo == "Admin")
            {
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            }
            else if (await _userManager.IsInRoleAsync(conta, "Admin"))
            {
                await _userManager.RemoveFromRoleAsync(conta, "Admin");
            }

            var propriedades = new AuthenticationProperties
            {
                IsPersistent = lembrar,
                // o login no site vence junto com o token da API
                ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(login.ExpiraEm, DateTimeKind.Utc)),
                AllowRefresh = false
            };

            await _signInManager.SignInWithClaimsAsync(conta, propriedades, claims);
        }
    }
}
