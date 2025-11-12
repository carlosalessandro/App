using App.Models.PDV;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace App.ViewModels
{
    public partial class NovaVendaViewModel : BaseViewModel
    {
        [ObservableProperty]
        private Venda _vendaAtual;

        [ObservableProperty]
        private Cliente? _clienteSelecionado;

        [ObservableProperty]
        private string? _categoriaSelecionada;

        [ObservableProperty]
        private string _buscaProdutoTexto = string.Empty;

        [ObservableProperty]
        private bool _resultadoBuscaVisivel;

        [ObservableProperty]
        private bool _clienteSelecionadoVisivel;

        [ObservableProperty]
        private bool _limparCarrinhoVisivel;

        [ObservableProperty]
        private bool _removerDescontoVisivel;

        [ObservableProperty]
        private bool _finalizarHabilitado;

        [ObservableProperty]
        private string _totalProdutosTexto = string.Empty;

        [ObservableProperty]
        private string _itensCarrinhoTexto = string.Empty;

        [ObservableProperty]
        private string _vendaNumeroTexto = string.Empty;

        [ObservableProperty]
        private string _subtotalTexto = string.Empty;

        [ObservableProperty]
        private string _descontoTexto = string.Empty;

        [ObservableProperty]
        private string _totalTexto = string.Empty;

        public ObservableCollection<Produto> Produtos { get; } = new();
        public ObservableCollection<Categoria> Categorias { get; } = new();
        public ObservableCollection<Produto> ProdutosFiltrados { get; } = new();
        public ObservableCollection<Produto> ResultadosBusca { get; } = new();
        public ObservableCollection<ItemVenda> ItensCarrinho { get; } = new();

        public NovaVendaViewModel()
        {
            Title = "Nova Venda";
            InicializarNovaVenda();
            _ = CarregarDadosAsync();
        }

        private void InicializarNovaVenda()
        {
            VendaAtual = new Venda
            {
                NumeroVenda = GerarNumeroVenda(),
                DataVenda = DateTime.Now,
                Status = StatusVenda.Pendente,
                FormaPagamento = FormaPagamento.Dinheiro
            };

            VendaNumeroTexto = $"Venda #{VendaAtual.NumeroVenda}";
            AtualizarTotais();
        }

        [RelayCommand]
        private async Task CarregarDadosAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                // TODO: Carregar do repositório real
                await CarregarProdutosMockAsync();
                await CarregarCategoriasMockAsync();

                AtualizarListaProdutos();
            });
        }

        private async Task CarregarProdutosMockAsync()
        {
            // Dados mock para demonstração
            var produtos = new List<Produto>
            {
                new Produto { Id = "1", Codigo = "001", Nome = "Coca-Cola 350ml", PrecoVenda = 4.50m, EstoqueAtual = 50, Categoria = "Bebidas", CodigoBarras = "7894900011517" },
                new Produto { Id = "2", Codigo = "002", Nome = "Pão Francês", PrecoVenda = 0.75m, EstoqueAtual = 100, Categoria = "Padaria", UnidadeMedida = "UN" },
                new Produto { Id = "3", Codigo = "003", Nome = "Leite Integral 1L", PrecoVenda = 5.20m, EstoqueAtual = 30, Categoria = "Laticínios", CodigoBarras = "7891000100103" },
                new Produto { Id = "4", Codigo = "004", Nome = "Arroz Tipo 1 5kg", PrecoVenda = 22.90m, EstoqueAtual = 20, Categoria = "Grãos", CodigoBarras = "7896036098765" },
                new Produto { Id = "5", Codigo = "005", Nome = "Feijão Preto 1kg", PrecoVenda = 8.50m, EstoqueAtual = 25, Categoria = "Grãos", CodigoBarras = "7891234567890" },
                new Produto { Id = "6", Codigo = "006", Nome = "Açúcar Cristal 1kg", PrecoVenda = 4.80m, EstoqueAtual = 40, Categoria = "Mercearia", CodigoBarras = "7890123456789" },
                new Produto { Id = "7", Codigo = "007", Nome = "Óleo de Soja 900ml", PrecoVenda = 6.90m, EstoqueAtual = 35, Categoria = "Mercearia", CodigoBarras = "7891098765432" },
                new Produto { Id = "8", Codigo = "008", Nome = "Sabonete Dove 90g", PrecoVenda = 3.20m, EstoqueAtual = 60, Categoria = "Higiene", CodigoBarras = "7891150056789" }
            };

            Produtos.Clear();
            foreach (var produto in produtos)
            {
                Produtos.Add(produto);
            }

            TotalProdutosTexto = $"{Produtos.Count} produtos";
        }

        private Task CarregarCategoriasMockAsync()
        {
            var categorias = new List<Categoria>
            {
                new Categoria { Id = "1", Nome = "Bebidas", Cor = "#3b82f6", Icone = "🥤" },
                new Categoria { Id = "2", Nome = "Padaria", Cor = "#f59e0b", Icone = "🍞" },
                new Categoria { Id = "3", Nome = "Laticínios", Cor = "#10b981", Icone = "🥛" },
                new Categoria { Id = "4", Nome = "Grãos", Cor = "#8b5cf6", Icone = "🌾" },
                new Categoria { Id = "5", Nome = "Mercearia", Cor = "#ef4444", Icone = "🛒" },
                new Categoria { Id = "6", Nome = "Higiene", Cor = "#06b6d4", Icone = "🧼" }
            };

            Categorias.Clear();
            foreach (var categoria in categorias)
            {
                Categorias.Add(categoria);
            }
            
            return Task.CompletedTask;
        }

        [RelayCommand]
        private void SelecionarCategoria(string? categoria)
        {
            CategoriaSelecionada = categoria;
            AtualizarListaProdutos();
        }

        private void AtualizarListaProdutos()
        {
            ProdutosFiltrados.Clear();

            var produtosFiltrados = string.IsNullOrEmpty(CategoriaSelecionada)
                ? Produtos
                : Produtos.Where(p => p.Categoria == CategoriaSelecionada);

            foreach (var produto in produtosFiltrados)
            {
                ProdutosFiltrados.Add(produto);
            }
        }

        [RelayCommand]
        private void BuscarProdutos()
        {
            var termo = BuscaProdutoTexto?.Trim().ToLower();

            if (string.IsNullOrEmpty(termo))
            {
                ResultadoBuscaVisivel = false;
                return;
            }

            var resultados = Produtos.Where(p =>
                p.Nome.ToLower().Contains(termo) ||
                p.Codigo.ToLower().Contains(termo) ||
                (p.CodigoBarras?.ToLower().Contains(termo) ?? false)
            ).Take(5);

            ResultadosBusca.Clear();
            foreach (var produto in resultados)
            {
                ResultadosBusca.Add(produto);
            }

            ResultadoBuscaVisivel = ResultadosBusca.Any();
        }

        [RelayCommand]
        private void AdicionarProdutoAoCarrinho(Produto produto)
        {
            try
            {
                if (produto.EstoqueAtual < 1)
                {
                    ErrorMessage = $"Produto {produto.Nome} não possui estoque disponível.";
                    return;
                }

                VendaAtual.AdicionarItem(produto, 1);
                AtualizarCarrinho();
                AtualizarTotais();

                // Limpar busca
                BuscaProdutoTexto = string.Empty;
                ResultadoBuscaVisivel = false;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erro ao adicionar produto: {ex.Message}";
            }
        }

        [RelayCommand]
        private void RemoverItemDoCarrinho(string itemId)
        {
            VendaAtual.RemoverItem(itemId);
            AtualizarCarrinho();
            AtualizarTotais();
        }

        private void AtualizarCarrinho()
        {
            ItensCarrinho.Clear();
            foreach (var item in VendaAtual.Itens)
            {
                ItensCarrinho.Add(item);
            }

            LimparCarrinhoVisivel = VendaAtual.Itens.Any();
            ItensCarrinhoTexto = $"{VendaAtual.QuantidadeItens} itens";
        }

        private void AtualizarTotais()
        {
            VendaAtual.CalcularTotais();

            SubtotalTexto = $"R$ {VendaAtual.SubTotal:F2}";
            DescontoTexto = $"R$ {VendaAtual.Desconto:F2}";
            TotalTexto = $"R$ {VendaAtual.ValorTotal:F2}";

            RemoverDescontoVisivel = VendaAtual.Desconto > 0;
            FinalizarHabilitado = VendaAtual.Itens.Any() && VendaAtual.ValorTotal > 0;
        }

        [RelayCommand]
        private async Task SelecionarCliente()
        {
            try
            {
                // TODO: Implementar seleção de cliente real
                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                var nome = await (mainPage?.DisplayPromptAsync("Cliente", "Nome do cliente:", "OK", "Cancelar") ?? Task.FromResult<string?>(null));
                if (!string.IsNullOrEmpty(nome))
                {
                    ClienteSelecionado = new Cliente { Nome = nome };
                    ClienteSelecionadoVisivel = true;
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erro ao selecionar cliente: {ex.Message}";
            }
        }

        [RelayCommand]
        private void RemoverCliente()
        {
            ClienteSelecionado = null;
            ClienteSelecionadoVisivel = false;
        }

        [RelayCommand]
        private async Task AplicarDesconto()
        {
            try
            {
                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                var descontoStr = await (mainPage?.DisplayPromptAsync("Desconto", "Valor do desconto (R$):", "OK", "Cancelar",
                    "0,00", -1, Keyboard.Numeric) ?? Task.FromResult<string?>(null));

                if (decimal.TryParse(descontoStr, out var desconto) && desconto >= 0)
                {
                    VendaAtual.AplicarDesconto(desconto);
                    AtualizarTotais();
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erro ao aplicar desconto: {ex.Message}";
            }
        }

        [RelayCommand]
        private void RemoverDesconto()
        {
            VendaAtual.AplicarDesconto(0);
            AtualizarTotais();
        }

        [RelayCommand]
        private void LimparCarrinho()
        {
            VendaAtual.Itens.Clear();
            AtualizarCarrinho();
            AtualizarTotais();
        }

        [RelayCommand]
        private async Task ScanearCodigoBarras()
        {
            try
            {
                // TODO: Implementar scanner de código de barras
                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                await (mainPage?.DisplayAlert("Scanner", "Funcionalidade de scanner em desenvolvimento.", "OK") ?? Task.CompletedTask);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erro no scanner: {ex.Message}";
            }
        }

        [RelayCommand]
        private void NovaVenda()
        {
            InicializarNovaVenda();
            AtualizarCarrinho();
        }

        [RelayCommand]
        private async Task SalvarVenda()
        {
            await ExecuteSafeAsync(async () =>
            {
                if (!VendaAtual.Itens.Any())
                {
                    ErrorMessage = "Adicione pelo menos um item à venda.";
                    return;
                }

                // TODO: Salvar no repositório
                await Task.Delay(1000); // Simular salvamento

                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                await (mainPage?.DisplayAlert("Sucesso", "Venda salva com sucesso!", "OK") ?? Task.CompletedTask);
            });
        }

        [RelayCommand]
        private async Task FinalizarVenda()
        {
            await ExecuteSafeAsync(async () =>
            {
                if (!VendaAtual.Itens.Any())
                {
                    ErrorMessage = "Adicione pelo menos um item à venda.";
                    return;
                }

                // Selecionar forma de pagamento
                var formasPagamento = new[] { "Dinheiro", "Cartão Débito", "Cartão Crédito", "PIX", "Cancelar" };
                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                var formaSelecionada = await (mainPage?.DisplayActionSheet("Forma de Pagamento", "Cancelar", null, formasPagamento) ?? Task.FromResult<string?>(null));

                if (formaSelecionada == "Cancelar" || formaSelecionada == null) return;

                VendaAtual.FormaPagamento = formaSelecionada switch
                {
                    "Dinheiro" => FormaPagamento.Dinheiro,
                    "Cartão Débito" => FormaPagamento.CartaoDebito,
                    "Cartão Crédito" => FormaPagamento.CartaoCredito,
                    "PIX" => FormaPagamento.Pix,
                    _ => FormaPagamento.Dinheiro
                };

                // Valor pago
                var valorPagoStr = await (mainPage?.DisplayPromptAsync("Pagamento",
                    $"Valor a pagar: {VendaAtual.ValorTotalFormatado}\nValor pago:",
                    "OK", "Cancelar", VendaAtual.ValorTotal.ToString("F2"), -1, Keyboard.Numeric) ?? Task.FromResult<string?>(null));

                if (valorPagoStr != null && decimal.TryParse(valorPagoStr, out var valorPago))
                {
                    VendaAtual.ValorPago = valorPago;
                    VendaAtual.CalcularTotais();

                    if (VendaAtual.PodeSerFinalizada())
                    {
                        VendaAtual.Finalizar();

                        // TODO: Salvar no repositório
                        await Task.Delay(1000);

                        var troco = VendaAtual.Troco > 0 ? $"\nTroco: R$ {VendaAtual.Troco:F2}" : "";
                        await (mainPage?.DisplayAlert("Venda Finalizada",
                            $"Venda #{VendaAtual.NumeroVenda} finalizada com sucesso!{troco}", "OK") ?? Task.CompletedTask);

                        // Navegar de volta
                        await Shell.Current.GoToAsync("..");
                    }
                    else
                    {
                        ErrorMessage = "Valor pago insuficiente.";
                    }
                }
            });
        }

        private string GerarNumeroVenda()
        {
            return DateTime.Now.ToString("yyyyMMddHHmmss");
        }

        // Método chamado quando o texto de busca muda
        partial void OnBuscaProdutoTextoChanged(string value)
        {
            BuscarProdutos();
        }
    }
}
