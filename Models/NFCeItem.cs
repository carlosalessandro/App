using SQLite;

namespace App.Models
{
    public class NFCeItem
    {
        [PrimaryKey]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string NFCeId { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Descricao { get; set; } = string.Empty;

        public decimal Quantidade { get; set; }

        [MaxLength(10)]
        public string UnidadeMedida { get; set; } = string.Empty;

        public decimal ValorUnitario { get; set; }

        public decimal ValorTotal { get; set; }

        [MaxLength(50)]
        public string? Categoria { get; set; }
    }
}