using App.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace App.Database
{
    public class AppDbContext : DbContext
    {
        private static readonly string DbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "app.db");

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<NFCe> NFCes { get; set; } = null!;
        public DbSet<NFCeItem> NFCeItems { get; set; } = null!;

        public AppDbContext()
        {
            SQLitePCL.Batteries.Init();
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite($"Data Source={DbPath}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configuração do modelo User
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // Configuração do relacionamento entre NFCe e NFCeItem
            modelBuilder.Entity<NFCe>()
                .HasMany(n => n.Itens)
                .WithOne()
                .HasForeignKey(i => i.NFCeId);

            base.OnModelCreating(modelBuilder);
        }

        // Método para inicializar usuário padrão
        public async Task InitializeDefaultUserAsync()
        {
            if (!Users.Any(u => u.Username == "admin"))
            {
                Users.Add(new User
                {
                    Username = "admin",
                    Password = "admin",
                    Name = "Administrador"
                });
                
                await SaveChangesAsync();
            }
        }
    }
}