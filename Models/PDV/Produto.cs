using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace App.Models.PDV
{
    public class Produto
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Nome { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Descricao { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecoVenda { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PrecoCusto { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal EstoqueAtual { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal? EstoqueMinimo { get; set; }

        [MaxLength(10)]
        public string UnidadeMedida { get; set; } = "UN";

        [MaxLength(100)]
        public string? Categoria { get; set; }

        [MaxLength(50)]
        public string? CodigoBarras { get; set; }

        [MaxLength(200)]
        public string? ImagemUrl { get; set; }

        public bool Ativo { get; set; } = true;

        public DateTime DataCriacao { get; set; } = DateTime.Now;

        public DateTime? DataUltimaVenda { get; set; }

        // Propriedades calculadas
        [NotMapped]
        public decimal? MargemLucro => PrecoCusto > 0 ? ((PrecoVenda - PrecoCusto.Value) / PrecoCusto.Value) * 100 : null;

        [NotMapped]
        public bool EstoqueBaixo => EstoqueMinimo.HasValue && EstoqueAtual <= EstoqueMinimo.Value;

        [NotMapped]
        public string PrecoFormatado => $"R$ {PrecoVenda:F2}";

        [NotMapped]
        public string EstoqueFormatado => $"{EstoqueAtual:F0} {UnidadeMedida}";

        // Relacionamentos
        public virtual ICollection<ItemVenda> ItensVenda { get; set; } = new List<ItemVenda>();
    }

    public class Categoria
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Descricao { get; set; }

        [MaxLength(50)]
        public string? Cor { get; set; }

        [MaxLength(50)]
        public string? Icone { get; set; }

        public bool Ativa { get; set; } = true;

        public int Ordem { get; set; }

        public DateTime DataCriacao { get; set; } = DateTime.Now;

        // Relacionamentos
        public virtual ICollection<Produto> Produtos { get; set; } = new List<Produto>();
    }
}
