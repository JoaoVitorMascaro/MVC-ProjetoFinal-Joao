namespace ProjetoFinal.Models
{
    public class ProdutoAdminViewModel
    {
        public Guid Id { get; set; }

        public string Identificacao { get; set; } = string.Empty;

        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public string Descricao { get; set; } = string.Empty;

        public int Estoque { get; set; }

        public int EstoqueOriginal { get; set; }

        public Guid IdCategoria { get; set; }

        public Guid IdMarca { get; set; }

        public List<OpcaoAdminDTO> Categorias { get; set; } = new();

        public List<OpcaoAdminDTO> Marcas { get; set; } = new();

        public List<InstrumentoDTO> Instrumentos { get; set; } = new();
    }

    public class OpcaoAdminDTO
    {
        public Guid Id { get; set; }

        public string Nome { get; set; } = string.Empty;
    }
}