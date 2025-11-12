using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace App.Models.PDV
{
    public class Venda
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(20)]
        public string NumeroVenda { get; set; } = string.Empty;

        public DateTime DataVenda { get; set; } = DateTime.Now;

        [MaxLength(100)]
        public string? NomeCliente { get; set; }

        [MaxLength(20)]
        public string? CpfCliente { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Desconto { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ValorTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ValorPago { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Troco { get; set; }

        [Required]
        public FormaPagamento FormaPagamento { get; set; }

        public StatusVenda Status { get; set; } = StatusVenda.Pendente;

        [MaxLength(500)]
        public string? Observacoes { get; set; }

        [MaxLength(100)]
        public string? Vendedor { get; set; }

        public DateTime? DataCancelamento { get; set; }

        [MaxLength(500)]
        public string? MotivoCancelamento { get; set; }

        // Propriedades calculadas
        [NotMapped]
        public int QuantidadeItens => Itens?.Sum(i => (int)i.Quantidade) ?? 0;

        [NotMapped]
        public decimal PercentualDesconto => SubTotal > 0 ? (Desconto / SubTotal) * 100 : 0;

        [NotMapped]
        public string StatusFormatado => Status switch
        {
            StatusVenda.Pendente => "Pendente",
            StatusVenda.Finalizada => "Finalizada",
            StatusVenda.Cancelada => "Cancelada",
            _ => "Desconhecido"
        };

        [NotMapped]
        public string FormaPagamentoFormatada => FormaPagamento switch
        {
            FormaPagamento.Dinheiro => "Dinheiro",
            FormaPagamento.CartaoDebito => "Cartão Débito",
            FormaPagamento.CartaoCredito => "Cartão Crédito",
            FormaPagamento.Pix => "PIX",
            FormaPagamento.Boleto => "Boleto",
            FormaPagamento.Prazo => "A Prazo",
            _ => "Não Informado"
        };

        [NotMapped]
        public string ValorTotalFormatado => $"R$ {ValorTotal:F2}";

        // Relacionamentos
        public virtual ICollection<ItemVenda> Itens { get; set; } = new List<ItemVenda>();

        // Métodos
        public void CalcularTotais()
        {
            SubTotal = Itens?.Sum(i => i.ValorTotal) ?? 0;
            ValorTotal = SubTotal - Desconto;
            Troco = ValorPago - ValorTotal;
        }

        public void AdicionarItem(Produto produto, decimal quantidade, decimal? precoUnitario = null)
        {
            var preco = precoUnitario ?? produto.PrecoVenda;
            
            var itemExistente = Itens.FirstOrDefault(i => i.ProdutoId == produto.Id);
            
            if (itemExistente != null)
            {
                itemExistente.Quantidade += quantidade;
                itemExistente.CalcularTotal();
            }
            else
            {
                var novoItem = new ItemVenda
                {
                    VendaId = Id,
                    ProdutoId = produto.Id,
                    NomeProduto = produto.Nome,
                    CodigoProduto = produto.Codigo,
                    Quantidade = quantidade,
                    PrecoUnitario = preco,
                    UnidadeMedida = produto.UnidadeMedida
                };
                novoItem.CalcularTotal();
                Itens.Add(novoItem);
            }
            
            CalcularTotais();
        }

        public void RemoverItem(string itemId)
        {
            var item = Itens.FirstOrDefault(i => i.Id == itemId);
            if (item != null)
            {
                Itens.Remove(item);
                CalcularTotais();
            }
        }

        public void AplicarDesconto(decimal valorDesconto)
        {
            Desconto = Math.Max(0, Math.Min(valorDesconto, SubTotal));
            CalcularTotais();
        }

        public bool PodeSerFinalizada()
        {
            return Status == StatusVenda.Pendente && 
                   Itens.Any() && 
                   ValorTotal > 0 && 
                   ValorPago >= ValorTotal;
        }

        public void Finalizar()
        {
            if (PodeSerFinalizada())
            {
                Status = StatusVenda.Finalizada;
                DataVenda = DateTime.Now;
            }
        }

        public void Cancelar(string motivo)
        {
            Status = StatusVenda.Cancelada;
            DataCancelamento = DateTime.Now;
            MotivoCancelamento = motivo;
        }
    }

    public class ItemVenda
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string VendaId { get; set; } = string.Empty;

        [Required]
        public string ProdutoId { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string NomeProduto { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? CodigoProduto { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal Quantidade { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecoUnitario { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ValorTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Desconto { get; set; }

        [MaxLength(10)]
        public string UnidadeMedida { get; set; } = "UN";

        [MaxLength(500)]
        public string? Observacoes { get; set; }

        // Propriedades calculadas
        [NotMapped]
        public string QuantidadeFormatada => $"{Quantidade:F0} {UnidadeMedida}";

        [NotMapped]
        public string PrecoFormatado => $"R$ {PrecoUnitario:F2}";

        [NotMapped]
        public string ValorTotalFormatado => $"R$ {ValorTotal:F2}";

        // Relacionamentos
        public virtual Venda? Venda { get; set; }
        public virtual Produto? Produto { get; set; }

        // Métodos
        public void CalcularTotal()
        {
            var subtotal = Quantidade * PrecoUnitario;
            ValorTotal = subtotal - (Desconto ?? 0);
        }
    }

    public enum StatusVenda
    {
        Pendente = 0,
        Finalizada = 1,
        Cancelada = 2
    }

    public enum FormaPagamento
    {
        Dinheiro = 0,
        CartaoDebito = 1,
        CartaoCredito = 2,
        Pix = 3,
        Boleto = 4,
        Prazo = 5
    }

    public class Cliente
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Cpf { get; set; }

        [MaxLength(20)]
        public string? Telefone { get; set; }

        [MaxLength(100)]
        public string? Email { get; set; }

        [MaxLength(200)]
        public string? Endereco { get; set; }

        public DateTime DataCadastro { get; set; } = DateTime.Now;

        public DateTime? DataUltimaCompra { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalCompras { get; set; }

        public int QuantidadeCompras { get; set; }

        public bool Ativo { get; set; } = true;

        // Propriedades calculadas
        [NotMapped]
        public decimal TicketMedio => QuantidadeCompras > 0 ? TotalCompras / QuantidadeCompras : 0;

        [NotMapped]
        public string TotalComprasFormatado => $"R$ {TotalCompras:F2}";

        // Relacionamentos
        public virtual ICollection<Venda> Vendas { get; set; } = new List<Venda>();
    }
}
