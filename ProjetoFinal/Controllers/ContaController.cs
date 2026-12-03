using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using ProjetoFinal.Services;

namespace ProjetoFinal.Controllers
{
    [Authorize]
    public class ContaController : Controller
    {
        private readonly ApiService _api;
        private readonly ApiSessao _sessao;
        private readonly UserManager<IdentityUser> _userManager;

        public ContaController(ApiService api, ApiSessao sessao, UserManager<IdentityUser> userManager)
        {
            _api = api;
            _sessao = sessao;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                return View(await _api.GetAsync<UsuarioAdminDTO>("Usuarios/me"));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return View((UsuarioAdminDTO?)null);
            }
        }

        // A senha precisa mudar nos dois lados: Identity e API
        [HttpPost]
        public async Task<IActionResult> AlterarSenha(AlterarSenhaViewModel model)
        {
            var conta = await _userManager.GetUserAsync(User);
            if (conta == null)
            {
                return Challenge();
            }

            if (model.NovaSenha != model.Confirmacao)
            {
                return Voltar("A confirmação não confere com a nova senha.");
            }

            if (!await _userManager.CheckPasswordAsync(conta, model.SenhaAtual))
            {
                return Voltar("Senha atual incorreta.");
            }

            foreach (var validador in _userManager.PasswordValidators)
            {
                var resultado = await validador.ValidateAsync(_userManager, conta, model.NovaSenha);
                if (!resultado.Succeeded)
                {
                    return Voltar(string.Join(" ", resultado.Errors.Select(e => e.Description)));
                }
            }

            try
            {
                await _api.PutAsync<object, object>("Usuarios/me/senha",
                    new { model.SenhaAtual, model.NovaSenha });

                var alteracao = await _userManager.ChangePasswordAsync(conta, model.SenhaAtual, model.NovaSenha);
                if (!alteracao.Succeeded)
                {
                    return Voltar(string.Join(" ", alteracao.Errors.Select(e => e.Description)));
                }

                var cpf = (await _userManager.GetClaimsAsync(conta))
                    .FirstOrDefault(c => c.Type == ApiSessao.ClaimCpf)?.Value ?? string.Empty;

                await _sessao.EntrarAsync(conta, await _sessao.LoginApiAsync(cpf, model.NovaSenha), false);

                TempData["Sucesso"] = "Senha alterada.";
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                return Voltar(ex.Message);
            }
        }

        private IActionResult Voltar(string erro)
        {
            TempData["Erro"] = erro;
            return RedirectToAction(nameof(Index));
        }
    }
}
