#nullable disable

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProjetoFinal.Services;

namespace ProjetoFinal.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApiService _api;
        private readonly ApiSessao _sessao;

        public RegisterModel(UserManager<IdentityUser> userManager, ApiService api, ApiSessao sessao)
        {
            _userManager = userManager;
            _api = api;
            _sessao = sessao;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Informe o nome.")]
            [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 100 caracteres.")]
            public string Nome { get; set; }

            [Required(ErrorMessage = "Informe o nome de usuário.")]
            [StringLength(30, MinimumLength = 3, ErrorMessage = "O nome de usuário deve ter entre 3 e 30 caracteres.")]
            public string NomeUsuario { get; set; }

            [Required(ErrorMessage = "Informe o CPF.")]
            public string Cpf { get; set; }

            [Required(ErrorMessage = "Informe o e-mail.")]
            [EmailAddress(ErrorMessage = "E-mail inválido.")]
            [StringLength(150)]
            public string Email { get; set; }

            [Required(ErrorMessage = "Informe a senha.")]
            [StringLength(72, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 72 caracteres.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "As senhas não conferem.")]
            public string ConfirmPassword { get; set; }
        }

        public void OnGet(string returnUrl = null)
        {
            ReturnUrl = LocalOuInicio(returnUrl);
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = LocalOuInicio(returnUrl);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var email = Input.Email.Trim().ToLowerInvariant();
            var cpf = ApiSessao.SoDigitos(Input.Cpf);

            var conta = await _userManager.FindByEmailAsync(email);
            if (conta != null &&
                (await _userManager.GetClaimsAsync(conta)).Any(c => c.Type == ApiSessao.ClaimCpf))
            {
                return Erro("Este e-mail já está cadastrado. Use a opção Entrar.");
            }

            // confere as regras de senha antes de criar qualquer coisa na API
            var candidata = new IdentityUser { UserName = email, Email = email };
            foreach (var validador in _userManager.PasswordValidators)
            {
                var validacao = await validador.ValidateAsync(_userManager, candidata, Input.Password);
                if (!validacao.Succeeded)
                {
                    return Erro(string.Join(" ", validacao.Errors.Select(e => e.Description)));
                }
            }

            try
            {
                await CriarOuReaproveitarNaApiAsync(cpf, email);

                var login = await _sessao.LoginApiAsync(cpf, Input.Password);

                var resultado = await SalvarContaAsync(conta, candidata, cpf);
                if (!resultado.Succeeded)
                {
                    return Erro(string.Join(" ", resultado.Errors.Select(e => e.Description)));
                }

                await _sessao.EntrarAsync(conta ?? candidata, login, false);
            }
            catch (ApiException ex)
            {
                return Erro(ex.Message);
            }

            return LocalRedirect(ReturnUrl);
        }

        // Se o usuário já existe na API (ex.: o administrador inicial), só liga as contas,
        // e apenas quando CPF, senha e e-mail informados são os mesmos de lá.
        private async Task CriarOuReaproveitarNaApiAsync(string cpf, string email)
        {
            try
            {
                await _api.PostAsync("Usuarios", new
                {
                    Input.Nome,
                    Input.NomeUsuario,
                    Email = email,
                    CPF = cpf,
                    Senha = Input.Password
                });
            }
            catch (ApiException original) when (original.StatusCode == 409)
            {
                try
                {
                    var login = await _sessao.LoginApiAsync(cpf, Input.Password);
                    var usuario = await _sessao.BuscarUsuarioAsync(login.Token);

                    if (string.Equals(usuario.Email, email, StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
                catch (ApiException ex) when (ex.StatusCode == 401)
                {
                    // não é o dono: mostra o conflito original
                }

                throw original;
            }
        }

        private async Task<IdentityResult> SalvarContaAsync(IdentityUser existente, IdentityUser nova, string cpf)
        {
            IdentityResult resultado;

            if (existente == null)
            {
                resultado = await _userManager.CreateAsync(nova, Input.Password);
            }
            else
            {
                // conta antiga, criada antes da integração: passa a usar a senha confirmada pela API
                resultado = await _userManager.RemovePasswordAsync(existente);
                if (resultado.Succeeded)
                {
                    resultado = await _userManager.AddPasswordAsync(existente, Input.Password);
                }
            }

            if (!resultado.Succeeded)
            {
                return resultado;
            }

            return await _userManager.AddClaimAsync(existente ?? nova, new Claim(ApiSessao.ClaimCpf, cpf));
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
