using System;
using System.Collections.Generic;
using SQLite;

namespace App.Models
{
    public class NFCe
    {
        [PrimaryKey]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [MaxLength(20)]
        public string CNPJ { get; set; } = string.Empty;

        [MaxLength(100)]
        public string NomeEmitente { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Estabelecimento { get; set; } = string.Empty;

        public DateTime DataEmissao { get; set; }

        public decimal ValorTotal { get; set; }

        [MaxLength(44)]
        public string? ChaveAcesso { get; set; }

        [MaxLength(2)]
        public string? UF { get; set; }

        [Ignore]
        public ICollection<NFCeItem> Itens { get; set; } = new List<NFCeItem>();

        // Alias para compatibilidade com o código existente
        [Ignore]
        public ICollection<NFCeItem> Items => Itens;
    }
}