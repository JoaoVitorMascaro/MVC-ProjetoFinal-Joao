#nullable disable

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProjetoFinal.Services;

namespace ProjetoFinal.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApiSessao _sessao;

        public LoginModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            ApiSessao sessao)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _sessao = sessao;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Informe o e-mail.")]
            [EmailAddress(ErrorMessage = "E-mail inválido.")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Informe a senha.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            ReturnUrl = LocalOuInicio(returnUrl);
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = LocalOuInicio(returnUrl);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var conta = await _userManager.FindByEmailAsync(Input.Email);
            if (conta == null)
            {
                return Erro("E-mail ou senha inválidos.");
            }

            var senha = await _signInManager.CheckPasswordSignInAsync(conta, Input.Password, lockoutOnFailure: true);
            if (senha.IsLockedOut)
            {
                return Erro("Conta bloqueada por alguns minutos após várias tentativas.");
            }
            if (!senha.Succeeded)
            {
                return Erro("E-mail ou senha inválidos.");
            }

            var cpf = (await _userManager.GetClaimsAsync(conta))
                .FirstOrDefault(c => c.Type == ApiSessao.ClaimCpf)?.Value;

            if (cpf == null)
            {
                return Erro("Esta conta ainda não está ligada à loja. Clique em Cadastrar e use o mesmo e-mail.");
            }

            try
            {
                var login = await _sessao.LoginApiAsync(cpf, Input.Password);
                await _sessao.EntrarAsync(conta, login, Input.RememberMe);
            }
            catch (ApiException ex)
            {
                return Erro(ex.StatusCode == 401
                    ? "A loja não reconheceu essa conta. A senha pode ter sido alterada ou a conta removida."
                    : ex.Message);
            }

            return LocalRedirect(ReturnUrl);
        }

        private string LocalOuInicio(string returnUrl) =>
            Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

        private IActionResult Erro(string mensagem)
        {
            ModelState.AddModelError(string.Empty, mensagem);
            return Page();
        }
    }
}
