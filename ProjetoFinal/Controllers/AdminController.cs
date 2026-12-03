using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProjetoFinal.Models;
using ProjetoFinal.Services;

namespace ProjetoFinal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApiService _apiService;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminController(ApiService apiService, UserManager<IdentityUser> userManager)
        {
            _apiService = apiService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel();

            try
            {
                model.Produtos = (await _apiService.GetAsync<PaginadoDTO<InstrumentoDTO>>("Instrumentos?Tamanho=1"))?.TotalItens;
                model.Categorias = (await ListarAsync<OpcaoAdminDTO>("Categorias")).Count;
                model.Marcas = (await ListarAsync<OpcaoAdminDTO>("Marcas")).Count;
                model.Usuarios = (await ListarAsync<UsuarioAdminDTO>("Usuarios")).Count;
                model.Pedidos = (await ListarAsync<CompraDTO>("Compras")).Count;
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return View(model);
        }

        // =========================
        // PRODUTOS
        // =========================

        public async Task<IActionResult> Produtos(string? busca)
        {
            var model = new ProdutoAdminViewModel();

            try
            {
                var instrumentos = new List<InstrumentoDTO>();
                PaginadoDTO<InstrumentoDTO>? pagina;
                var numero = 1;

                // a API entrega no máximo 100 por página
                do
                {
                    pagina = await _apiService.GetAsync<PaginadoDTO<InstrumentoDTO>>(
                        $"Instrumentos?Tamanho=100&Pagina={numero++}");
                    instrumentos.AddRange(pagina?.Itens ?? new());
                }
                while (pagina != null && pagina.Pagina < pagina.TotalPaginas);

                if (!string.IsNullOrWhiteSpace(busca))
                {
                    instrumentos = instrumentos
                        .Where(p =>
                            p.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                            p.Marca.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                            p.Categoria.Contains(busca, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                model.Instrumentos = instrumentos;
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return View(model);
        }

        public async Task<IActionResult> NovoProduto()
        {
            return await FormularioProduto(new ProdutoAdminViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> NovoProduto(ProdutoAdminViewModel model)
        {
            try
            {
                await _apiService.PostAsync("Instrumentos", new
                {
                    Identificação = model.Identificacao,
                    model.Nome,
                    model.Preco,
                    model.Descricao,
                    model.Estoque,
                    model.IdCategoria,
                    model.IdMarca
                });

                TempData["Sucesso"] = "Produto cadastrado com sucesso!";
                return RedirectToAction(nameof(Produtos));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return await FormularioProduto(model);
            }
        }

        public async Task<IActionResult> EditarProduto(Guid id)
        {
            try
            {
                var instrumento = await _apiService.GetAsync<InstrumentoDTO>($"Instrumentos/{id}");
                if (instrumento == null)
                    return NotFound();

                var model = new ProdutoAdminViewModel
                {
                    Id = instrumento.Id,
                    Identificacao = instrumento.Identificação,
                    Nome = instrumento.Nome,
                    Preco = instrumento.Preco,
                    Descricao = instrumento.Descricao,
                    Estoque = instrumento.Estoque,
                    EstoqueOriginal = instrumento.Estoque,
                    Categorias = await ListarAsync<OpcaoAdminDTO>("Categorias"),
                    Marcas = await ListarAsync<OpcaoAdminDTO>("Marcas")
                };

                model.IdCategoria = model.Categorias.FirstOrDefault(c => c.Nome == instrumento.Categoria)?.Id ?? Guid.Empty;
                model.IdMarca = model.Marcas.FirstOrDefault(m => m.Nome == instrumento.Marca)?.Id ?? Guid.Empty;

                return View("ProdutoFormulario", model);
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return RedirectToAction(nameof(Produtos));
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditarProduto(ProdutoAdminViewModel model)
        {
            try
            {
                await _apiService.PutAsync<object, object>($"Instrumentos/{model.Id}", new
                {
                    model.Id,
                    Identificação = model.Identificacao,
                    model.Nome,
                    model.Preco,
                    model.Descricao,
                    model.Estoque,
                    model.IdCategoria,
                    model.IdMarca
                });

                // o estoque só muda pela rota de ajuste da API
                var variacao = model.Estoque - model.EstoqueOriginal;
                if (variacao != 0)
                {
                    await _apiService.PostAsync($"Instrumentos/{model.Id}/estoque", new
                    {
                        Tipo = "Ajuste",
                        Quantidade = variacao,
                        Motivo = "Ajuste pelo painel administrativo"
                    });
                }

                TempData["Sucesso"] = "Produto atualizado com sucesso!";
                return RedirectToAction(nameof(Produtos));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return await FormularioProduto(model);
            }
        }

        [HttpPost]
        public Task<IActionResult> ExcluirProduto(Guid id) =>
            ExecutarAsync(() => _apiService.DeleteAsync($"Instrumentos/{id}"),
                "Produto excluído com sucesso!", nameof(Produtos));

        private async Task<IActionResult> FormularioProduto(ProdutoAdminViewModel model)
        {
            try
            {
                model.Categorias = await ListarAsync<OpcaoAdminDTO>("Categorias");
                model.Marcas = await ListarAsync<OpcaoAdminDTO>("Marcas");
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return View("ProdutoFormulario", model);
        }

        // =========================
        // CATEGORIAS E MARCAS (mesmas telas)
        // =========================

        public Task<IActionResult> Categorias() => Opcoes("Categorias");

        public IActionResult NovaCategoria() => FormularioOpcao("Categorias", new CategoriaAdminViewModel());

        [HttpPost]
        public Task<IActionResult> NovaCategoria(CategoriaAdminViewModel model) => SalvarOpcao("Categorias", model);

        public Task<IActionResult> EditarCategoria(Guid id) => CarregarOpcao("Categorias", id);

        [HttpPost]
        public Task<IActionResult> EditarCategoria(CategoriaAdminViewModel model) => SalvarOpcao("Categorias", model);

        [HttpPost]
        public Task<IActionResult> ExcluirCategoria(Guid id) =>
            ExecutarAsync(() => _apiService.DeleteAsync($"Categorias/{id}"),
                "Categoria excluída com sucesso!", nameof(Categorias));

        public Task<IActionResult> Marcas() => Opcoes("Marcas");

        public IActionResult NovaMarca() => FormularioOpcao("Marcas", new CategoriaAdminViewModel());

        [HttpPost]
        public Task<IActionResult> NovaMarca(CategoriaAdminViewModel model) => SalvarOpcao("Marcas", model);

        public Task<IActionResult> EditarMarca(Guid id) => CarregarOpcao("Marcas", id);

        [HttpPost]
        public Task<IActionResult> EditarMarca(CategoriaAdminViewModel model) => SalvarOpcao("Marcas", model);

        [HttpPost]
        public Task<IActionResult> ExcluirMarca(Guid id) =>
            ExecutarAsync(() => _apiService.DeleteAsync($"Marcas/{id}"),
                "Marca excluída com sucesso!", nameof(Marcas));

        private async Task<IActionResult> Opcoes(string recurso)
        {
            ViewData["Recurso"] = recurso;
            var model = new CategoriaAdminViewModel();

            try
            {
                model.Categorias = await ListarAsync<OpcaoAdminDTO>(recurso);
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return View("Opcoes", model);
        }

        private IActionResult FormularioOpcao(string recurso, CategoriaAdminViewModel model)
        {
            ViewData["Recurso"] = recurso;
            return View("OpcaoFormulario", model);
        }

        private async Task<IActionResult> CarregarOpcao(string recurso, Guid id)
        {
            try
            {
                var opcao = await _apiService.GetAsync<OpcaoAdminDTO>($"{recurso}/{id}");
                if (opcao == null)
                    return NotFound();

                return FormularioOpcao(recurso, new CategoriaAdminViewModel { Id = opcao.Id, Nome = opcao.Nome });
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return RedirectToAction(recurso);
            }
        }

        private async Task<IActionResult> SalvarOpcao(string recurso, CategoriaAdminViewModel model)
        {
            try
            {
                if (model.Id == Guid.Empty)
                {
                    await _apiService.PostAsync(recurso, new { model.Nome });
                }
                else
                {
                    await _apiService.PutAsync<object, object>($"{recurso}/{model.Id}", new { model.Id, model.Nome });
                }

                TempData["Sucesso"] = "Dados salvos com sucesso!";
                return RedirectToAction(recurso);
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return FormularioOpcao(recurso, model);
            }
        }

        // =========================
        // CLIENTES
        // =========================

        public async Task<IActionResult> Clientes()
        {
            try
            {
                return View(await ListarAsync<UsuarioAdminDTO>("Usuarios"));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return View(new List<UsuarioAdminDTO>());
            }
        }

        public async Task<IActionResult> EditarCliente(Guid id)
        {
            try
            {
                var cliente = await _apiService.GetAsync<UsuarioAdminDTO>($"Usuarios/{id}");
                if (cliente == null)
                    return NotFound();

                return View("ClienteFormulario", new ClienteAdminViewModel
                {
                    Id = cliente.Id,
                    Nome = cliente.Nome,
                    NomeUsuario = cliente.NomeUsuario,
                    Email = cliente.Email,
                    CPF = cliente.CPF,
                    Cargo = cliente.Cargo
                });
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return RedirectToAction(nameof(Clientes));
            }
        }

        // O e-mail e o CPF são a ligação com a conta de login, por isso não são editáveis aqui
        [HttpPost]
        public async Task<IActionResult> EditarCliente(ClienteAdminViewModel model)
        {
            try
            {
                var atual = await _apiService.GetAsync<UsuarioAdminDTO>($"Usuarios/{model.Id}");
                if (atual == null)
                    return NotFound();

                await _apiService.PutAsync<object, object>($"Usuarios/{model.Id}", new
                {
                    model.Nome,
                    model.NomeUsuario,
                    atual.Email,
                    atual.CPF
                });

                TempData["Sucesso"] = "Cliente atualizado com sucesso!";
                return RedirectToAction(nameof(Clientes));
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return View("ClienteFormulario", model);
            }
        }

        [HttpPost]
        public Task<IActionResult> AlterarCargoCliente(Guid id, string cargo) =>
            ExecutarAsync(
                () => _apiService.PatchAsync<object, object>($"Usuarios/{id}/cargo", new { Cargo = cargo }),
                "Cargo atualizado. A pessoa precisa entrar novamente.", nameof(Clientes));

        [HttpPost]
        public Task<IActionResult> ExcluirCliente(Guid id) =>
            ExecutarAsync(async () =>
            {
                var cliente = await _apiService.GetAsync<UsuarioAdminDTO>($"Usuarios/{id}");
                await _apiService.DeleteAsync($"Usuarios/{id}");

                // remove também a conta de login, para não sobrar conta sem usuário
                var conta = cliente == null ? null : await _userManager.FindByEmailAsync(cliente.Email);
                if (conta != null)
                {
                    await _userManager.DeleteAsync(conta);
                }
            }, "Cliente excluído com sucesso!", nameof(Clientes));

        // =========================
        // PEDIDOS
        // =========================

        public async Task<IActionResult> Pedidos(string? busca)
        {
            try
            {
                var compras = await ListarAsync<CompraDTO>("Compras");

                if (!string.IsNullOrWhiteSpace(busca))
                {
                    compras = compras
                        .Where(c =>
                            c.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                            c.Numero.Contains(busca.TrimStart('#'), StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                return View(compras.OrderByDescending(c => c.DataCompra).ToList());
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
                return View(new List<CompraDTO>());
            }
        }

        // =========================
        // APOIO
        // =========================

        private async Task<List<T>> ListarAsync<T>(string endpoint) =>
            await _apiService.GetAsync<List<T>>(endpoint) ?? new List<T>();

        private async Task<IActionResult> ExecutarAsync(Func<Task> operacao, string sucesso, string destino)
        {
            try
            {
                await operacao();
                TempData["Sucesso"] = sucesso;
            }
            catch (ApiException ex) when (ex.StatusCode != 401)
            {
                TempData["Erro"] = ex.Message;
            }

            return RedirectToAction(destino);
        }
    }
}
