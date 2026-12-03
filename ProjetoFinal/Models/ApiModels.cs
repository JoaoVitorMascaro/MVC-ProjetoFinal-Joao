namespace ProjetoFinal.Models
{
    // Espelham as respostas da API (APItoPFinal/DTOs e Models)

    public class LoginApiResposta
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiraEm { get; set; }
    }

    public class CarrinhoDTO
    {
        public List<CarrinhoItemDTO> Itens { get; set; } = new();
        public int TotalUnidades { get; set; }
        public decimal ValorTotal { get; set; }
        public bool PodeFinalizar { get; set; }
    }

    public class CarrinhoItemDTO
    {
        public Guid InstrumentoId { get; set; }
        public string Identificação { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public decimal PrecoUnitario { get; set; }
        public int Quantidade { get; set; }
        public int Estoque { get; set; }
        public decimal Subtotal { get; set; }
        public bool EstoqueSuficiente { get; set; }
        public string? Aviso { get; set; }

        // não vem no carrinho: o MVC busca em GET Instrumentos/{id}
        public string Marca { get; set; } = string.Empty;
    }

    // GET Compras (lista, sem itens) e GET Compras/{id} (com itens)
    public class CompraDTO
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public DateTime DataCompra { get; set; }
        public Guid UsuarioId { get; set; }
        public decimal ValorTotal { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? DataCancelamento { get; set; }
        public List<CompraItemDTO> Itens { get; set; } = new();

        public string Numero => Id.ToString("N")[..8].ToUpperInvariant();

        // a API grava em UTC
        public DateTime DataLocal => DateTime.SpecifyKind(DataCompra, DateTimeKind.Utc).ToLocalTime();

        public bool Ativa => Status == "Ativa";
    }

    public class CompraItemDTO
    {
        public Guid InstrumentoId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public int Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class CatalogoViewModel
    {
        public PaginadoDTO<InstrumentoDTO> Produtos { get; set; } = new();
        public List<OpcaoAdminDTO> Categorias { get; set; } = new();
        public List<OpcaoAdminDTO> Marcas { get; set; } = new();
        public string? Busca { get; set; }
        public Guid? CategoriaId { get; set; }
        public Guid? MarcaId { get; set; }
        public string? Ordem { get; set; }
        public bool ErroApi { get; set; }

        public bool Filtrando => !string.IsNullOrWhiteSpace(Busca) || CategoriaId.HasValue || MarcaId.HasValue;
    }

    public class DashboardViewModel
    {
        public int? Produtos { get; set; }
        public int? Categorias { get; set; }
        public int? Marcas { get; set; }
        public int? Usuarios { get; set; }
        public int? Pedidos { get; set; }
    }

    public class AlterarSenhaViewModel
    {
        public string SenhaAtual { get; set; } = string.Empty;
        public string NovaSenha { get; set; } = string.Empty;
        public string Confirmacao { get; set; } = string.Empty;
    }
}
