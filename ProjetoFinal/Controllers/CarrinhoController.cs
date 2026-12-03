using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using ProjetoFinal.Services;

namespace ProjetoFinal.Controllers
{
    [Authorize]
    public class CarrinhoController : Controller
    {
        private readonly ApiService _api;

        public CarrinhoController(ApiService api)
        {
            _api = api;
        }

        public async Task<IActionResult> Index()
        {
            return View(await CarregarAsync());
        }

        // revisão antes de confirmar
        public async Task<IActionResult> Checkout()
        {
            var carrinho = await CarregarAsync();

            if (carrinho == null || !carrinho.PodeFinalizar)
            {
                return RedirectToAction(nameof(Index));
            }

            return View(carrinho);
        }

        [HttpPost]
        public async Task<IActionResult> Adicionar(Guid instrumentoId, int quantidade = 1, string? returnUrl = null)
        {
            await ExecutarAsync(
                () => _api.PostAsync("Carrinho/itens", new { InstrumentoId = instrumentoId, Quantidade = quantidade }),
                "Produto adicionado ao carrinho.");

            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Atualizar(Guid instrumentoId, int quantidade)
        {
            await ExecutarAsync(
                () => _api.PutAsync<object, CarrinhoDTO>($"Carrinho/itens/{instrumentoId}", new { Quantidade = quantidade }),
                "Quantidade atualizada.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Remover(Guid instrumentoId)
        {
            await ExecutarAsync(
                () => _api.DeleteAsync($"Carrinho/itens/{instrumentoId}"),
                "Produto removido.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Esvaziar()
        {
            await ExecutarAsync(() => _api.DeleteAsync("Carrinho"), "Carrinho esvaziado.");

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Finalizar()
        {
            try
            {
                var compra = await _api.PostAsync<object?, CompraDTO>("Carrinho/finalizar", null);

                TempData["Sucesso"] = "Pedido confirmado! Esta é uma compra demonstrativa: nenhum pagamento foi cobrado.";

                return compra == null
                    ? RedirectToAction("Index", "Compras")
                    : RedirectToAction("Detalhes", "Compras", new { id = compra.Id });
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task ExecutarAsync(Func<Task> operacao, string mensagemSucesso)
        {
            try
            {
                await operacao();
                TempData["Sucesso"] = mensagemSucesso;
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }
        }

        // null = não foi possível carregar (diferente de carrinho vazio)
        private async Task<CarrinhoDTO?> CarregarAsync()
        {
            try
            {
                var carrinho = await _api.GetAsync<CarrinhoDTO>("Carrinho") ?? new CarrinhoDTO();

                await Task.WhenAll(carrinho.Itens.Select(async item =>
                {
                    var instrumento = await _api.GetAsync<InstrumentoDTO>($"Instrumentos/{item.InstrumentoId}");
                    item.Marca = instrumento?.Marca ?? string.Empty;
                }));

                return carrinho;
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return null;
            }
        }
    }
}
