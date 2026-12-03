
namespace ProjetoFinal.Models
{
    public class CategoriaAdminViewModel
    {
        public Guid Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public List<OpcaoAdminDTO> Categorias { get; set; } = new();
    }
}
