using App.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace App.Services
{
    /// <summary>
    /// Interface para repositório de NFC-e
    /// </summary>
    public interface INFCeRepository
    {
        Task<NFCe?> GetByIdAsync(string id);
        Task<NFCe?> GetByChaveAcessoAsync(string chaveAcesso);
        Task<List<NFCe>> GetAllAsync();
        Task<List<NFCe>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<List<NFCe>> GetByEmitenteAsync(string emitente);
        Task<NFCe> AddAsync(NFCe nfce);
        Task<NFCe> UpdateAsync(NFCe nfce);
        Task<bool> DeleteAsync(string id);
        Task<bool> ExistsAsync(string chaveAcesso);
        Task<int> CountAsync();
        Task<decimal> GetTotalValueAsync();
    }

    /// <summary>
    /// Implementação do repositório de NFC-e usando Entity Framework
    /// </summary>
    public class NFCeRepository : INFCeRepository
    {
        private readonly AppDbContext _context;

        public NFCeRepository(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<NFCe?> GetByIdAsync(string id)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Buscando NFC-e por ID: {id}");
                
                var nfce = await _context.NFCes
                    .Include(n => n.Itens)
                    .FirstOrDefaultAsync(n => n.Id == id);

                Debug.WriteLine($"[NFCeRepository] NFC-e encontrada: {nfce != null}");
                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao buscar por ID: {ex.Message}");
                throw;
            }
        }

        public async Task<NFCe?> GetByChaveAcessoAsync(string chaveAcesso)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Buscando NFC-e por chave: {chaveAcesso}");
                
                var nfce = await _context.NFCes
                    .Include(n => n.Itens)
                    .FirstOrDefaultAsync(n => n.ChaveAcesso == chaveAcesso);

                Debug.WriteLine($"[NFCeRepository] NFC-e encontrada: {nfce != null}");
                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao buscar por chave: {ex.Message}");
                throw;
            }
        }

        public async Task<List<NFCe>> GetAllAsync()
        {
            try
            {
                Debug.WriteLine("[NFCeRepository] Buscando todas as NFC-e");
                
                var nfces = await _context.NFCes
                    .Include(n => n.Itens)
                    .OrderByDescending(n => n.DataEmissao)
                    .ToListAsync();

                Debug.WriteLine($"[NFCeRepository] {nfces.Count} NFC-e encontradas");
                return nfces;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao buscar todas: {ex.Message}");
                throw;
            }
        }

        public async Task<List<NFCe>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Buscando NFC-e entre {startDate:dd/MM/yyyy} e {endDate:dd/MM/yyyy}");
                
                var nfces = await _context.NFCes
                    .Include(n => n.Itens)
                    .Where(n => n.DataEmissao >= startDate && n.DataEmissao <= endDate)
                    .OrderByDescending(n => n.DataEmissao)
                    .ToListAsync();

                Debug.WriteLine($"[NFCeRepository] {nfces.Count} NFC-e encontradas no período");
                return nfces;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao buscar por período: {ex.Message}");
                throw;
            }
        }

        public async Task<List<NFCe>> GetByEmitenteAsync(string emitente)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Buscando NFC-e do emitente: {emitente}");
                
                var nfces = await _context.NFCes
                    .Include(n => n.Itens)
                    .Where(n => n.NomeEmitente.Contains(emitente))
                    .OrderByDescending(n => n.DataEmissao)
                    .ToListAsync();

                Debug.WriteLine($"[NFCeRepository] {nfces.Count} NFC-e encontradas para o emitente");
                return nfces;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao buscar por emitente: {ex.Message}");
                throw;
            }
        }

        public async Task<NFCe> AddAsync(NFCe nfce)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Adicionando NFC-e: {nfce.NomeEmitente}");
                
                // Verificar se já existe
                var existing = await GetByChaveAcessoAsync(nfce.ChaveAcesso ?? "");
                if (existing != null)
                {
                    Debug.WriteLine("[NFCeRepository] NFC-e já existe, atualizando...");
                    return await UpdateAsync(nfce);
                }

                // Garantir que tem ID
                if (string.IsNullOrEmpty(nfce.Id))
                {
                    nfce.Id = Guid.NewGuid().ToString();
                }

                // Garantir IDs dos itens
                if (nfce.Itens != null)
                {
                    foreach (var item in nfce.Itens)
                    {
                        if (string.IsNullOrEmpty(item.Id))
                        {
                            item.Id = Guid.NewGuid().ToString();
                        }
                        item.NFCeId = nfce.Id;
                    }
                }

                _context.NFCes.Add(nfce);
                await _context.SaveChangesAsync();

                Debug.WriteLine($"[NFCeRepository] ✅ NFC-e salva com ID: {nfce.Id}");
                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] ❌ Erro ao adicionar: {ex.Message}");
                throw;
            }
        }

        public async Task<NFCe> UpdateAsync(NFCe nfce)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Atualizando NFC-e: {nfce.Id}");
                
                var existing = await _context.NFCes
                    .Include(n => n.Itens)
                    .FirstOrDefaultAsync(n => n.Id == nfce.Id);

                if (existing == null)
                {
                    throw new InvalidOperationException($"NFC-e com ID {nfce.Id} não encontrada");
                }

                // Atualizar propriedades básicas
                existing.NomeEmitente = nfce.NomeEmitente;
                existing.Estabelecimento = nfce.Estabelecimento;
                existing.CNPJ = nfce.CNPJ;
                existing.DataEmissao = nfce.DataEmissao;
                existing.ValorTotal = nfce.ValorTotal;
                existing.ChaveAcesso = nfce.ChaveAcesso;
                existing.UF = nfce.UF;

                // Remover itens antigos
                _context.NFCeItens.RemoveRange(existing.Itens);

                // Adicionar novos itens
                if (nfce.Itens != null)
                {
                    foreach (var item in nfce.Itens)
                    {
                        if (string.IsNullOrEmpty(item.Id))
                        {
                            item.Id = Guid.NewGuid().ToString();
                        }
                        item.NFCeId = existing.Id;
                        existing.Itens.Add(item);
                    }
                }

                await _context.SaveChangesAsync();

                Debug.WriteLine($"[NFCeRepository] ✅ NFC-e atualizada: {existing.Id}");
                return existing;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] ❌ Erro ao atualizar: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> DeleteAsync(string id)
        {
            try
            {
                Debug.WriteLine($"[NFCeRepository] Deletando NFC-e: {id}");
                
                var nfce = await _context.NFCes
                    .Include(n => n.Itens)
                    .FirstOrDefaultAsync(n => n.Id == id);

                if (nfce == null)
                {
                    Debug.WriteLine("[NFCeRepository] NFC-e não encontrada para deletar");
                    return false;
                }

                _context.NFCes.Remove(nfce);
                await _context.SaveChangesAsync();

                Debug.WriteLine($"[NFCeRepository] ✅ NFC-e deletada: {id}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] ❌ Erro ao deletar: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> ExistsAsync(string chaveAcesso)
        {
            try
            {
                var exists = await _context.NFCes
                    .AnyAsync(n => n.ChaveAcesso == chaveAcesso);

                Debug.WriteLine($"[NFCeRepository] NFC-e existe ({chaveAcesso}): {exists}");
                return exists;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao verificar existência: {ex.Message}");
                throw;
            }
        }

        public async Task<int> CountAsync()
        {
            try
            {
                var count = await _context.NFCes.CountAsync();
                Debug.WriteLine($"[NFCeRepository] Total de NFC-e: {count}");
                return count;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao contar: {ex.Message}");
                throw;
            }
        }

        public async Task<decimal> GetTotalValueAsync()
        {
            try
            {
                var total = await _context.NFCes.SumAsync(n => n.ValorTotal);
                Debug.WriteLine($"[NFCeRepository] Valor total das NFC-e: R$ {total:F2}");
                return total;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeRepository] Erro ao calcular total: {ex.Message}");
                throw;
            }
        }
    }

    /// <summary>
    /// Contexto do banco de dados
    /// </summary>
    public class AppDbContext : DbContext
    {
        public DbSet<NFCe> NFCes { get; set; } = null!;
        public DbSet<NFCeItem> NFCeItens { get; set; } = null!;

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configurar NFCe
            modelBuilder.Entity<NFCe>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).IsRequired();
                entity.Property(e => e.NomeEmitente).IsRequired().HasMaxLength(200);
                entity.Property(e => e.CNPJ).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Estabelecimento).HasMaxLength(200);
                entity.Property(e => e.ChaveAcesso).HasMaxLength(44);
                entity.Property(e => e.UF).HasMaxLength(2);
                entity.Property(e => e.ValorTotal).HasColumnType("decimal(18,2)");
                
                entity.HasIndex(e => e.ChaveAcesso).IsUnique();
                entity.HasIndex(e => e.DataEmissao);
                entity.HasIndex(e => e.NomeEmitente);
            });

            // Configurar NFCeItem
            modelBuilder.Entity<NFCeItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).IsRequired();
                entity.Property(e => e.NFCeId).IsRequired();
                entity.Property(e => e.Descricao).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Codigo).HasMaxLength(50);
                entity.Property(e => e.UnidadeMedida).HasMaxLength(10);
                entity.Property(e => e.Categoria).HasMaxLength(100);
                entity.Property(e => e.Quantidade).HasColumnType("decimal(18,3)");
                entity.Property(e => e.ValorUnitario).HasColumnType("decimal(18,2)");
                entity.Property(e => e.ValorTotal).HasColumnType("decimal(18,2)");

                entity.HasOne<NFCe>()
                      .WithMany(n => n.Itens)
                      .HasForeignKey(e => e.NFCeId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(e => e.NFCeId);
                entity.HasIndex(e => e.Codigo);
                entity.HasIndex(e => e.Descricao);
            });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Configuração padrão para SQLite
                var dbPath = Path.Combine(FileSystem.AppDataDirectory, "nfce.db");
                optionsBuilder.UseSqlite($"Data Source={dbPath}");
                
                Debug.WriteLine($"[AppDbContext] Banco de dados: {dbPath}");
            }
        }

        internal async Task<User?> FirstOrDefaultAsync(Func<object, bool> value)
        {
            throw new NotImplementedException();
        }
    }
}
