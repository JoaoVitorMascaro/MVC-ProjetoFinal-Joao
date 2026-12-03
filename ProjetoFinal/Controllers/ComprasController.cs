using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using ProjetoFinal.Services;

namespace ProjetoFinal.Controllers
{
    [Authorize]
    public class ComprasController : Controller
    {
        private readonly ApiService _api;

        public ComprasController(ApiService api)
        {
            _api = api;
        }

        // "Meus pedidos": só os do próprio usuário, inclusive quando ele é administrador
        public async Task<IActionResult> Index()
        {
            try
            {
                var eu = await _api.GetAsync<UsuarioAdminDTO>("Usuarios/me");
                var compras = await _api.GetAsync<List<CompraDTO>>("Compras") ?? new();

                var minhas = compras
                    .Where(c => c.UsuarioId == eu?.Id)
                    .OrderByDescending(c => c.DataCompra)
                    .ToList();

                return View(minhas);
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return View((List<CompraDTO>?)null);
            }
        }

        // a API só devolve a compra para o dono ou para um administrador
        public async Task<IActionResult> Detalhes(Guid id)
        {
            try
            {
                var compra = await _api.GetAsync<CompraDTO>($"Compras/{id}");
                return compra == null ? NotFound() : View(compra);
            }
            catch (ApiException ex) when (ex.StatusCode is 403 or 404)
            {
                return NotFound();
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Cancelar(Guid id)
        {
            try
            {
                await _api.PostAsync($"Compras/{id}/cancelar");
                TempData["Sucesso"] = "Pedido cancelado. Os itens voltaram ao estoque.";
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return RedirectToAction(nameof(Detalhes), new { id });
        }
    }
}
