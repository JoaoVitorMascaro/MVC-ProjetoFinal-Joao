using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using ProjetoFinal.Services;

namespace ProjetoFinal.Infra
{
    // Número de itens mostrado no ícone do carrinho
    public class CarrinhoContadorViewComponent : ViewComponent
    {
        private readonly ApiService _api;

        public CarrinhoContadorViewComponent(ApiService api)
        {
            _api = api;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var total = 0;

            if (User.Identity?.IsAuthenticated == true)
            {
                try
                {
                    total = (await _api.GetAsync<CarrinhoDTO>("Carrinho"))?.TotalUnidades ?? 0;
                }
                catch (ApiException)
                {
                    // o contador não pode derrubar a página inteira
                }
            }

            return View(total);
        }
    }
}
