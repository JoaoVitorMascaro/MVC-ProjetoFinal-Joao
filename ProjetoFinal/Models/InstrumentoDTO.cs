
namespace ProjetoFinal.Models
{
    public class InstrumentoDTO
    {
        public Guid Id { get; set; }

        public string Identificação { get; set; } = string.Empty;

        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public string Descricao { get; set; } = string.Empty;

        public int Estoque { get; set; }

        public bool Disponibilidade { get; set; }

        public string Categoria { get; set; } = string.Empty;

        public string Marca { get; set; } = string.Empty;
    }
}
