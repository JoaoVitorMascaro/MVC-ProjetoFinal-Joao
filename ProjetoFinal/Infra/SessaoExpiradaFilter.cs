using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ProjetoFinal.Services;

namespace ProjetoFinal.Infra
{
    // Se a API responder 401 (token vencido ou usuário alterado), encerra o login e pede para entrar de novo.
    public class SessaoExpiradaFilter : IAsyncExceptionFilter
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ITempDataDictionaryFactory _tempData;

        public SessaoExpiradaFilter(
            SignInManager<IdentityUser> signInManager,
            ITempDataDictionaryFactory tempData)
        {
            _signInManager = signInManager;
            _tempData = tempData;
        }

        public async Task OnExceptionAsync(ExceptionContext context)
        {
            if (context.Exception is not ApiException { StatusCode: 401 })
            {
                return;
            }

            await _signInManager.SignOutAsync();

            var tempData = _tempData.GetTempData(context.HttpContext);
            tempData["ErrorMessage"] = "Sua sessão expirou. Entre novamente.";
            tempData.Save();

            var requisicao = context.HttpContext.Request;
            var voltarPara = HttpMethods.IsGet(requisicao.Method)
                ? requisicao.PathBase + requisicao.Path + requisicao.QueryString
                : "/Carrinho";

            context.Result = new RedirectToPageResult(
                "/Account/Login",
                new { area = "Identity", returnUrl = voltarPara });
            context.ExceptionHandled = true;
        }
    }
}
