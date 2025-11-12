using App.Models;
using App.Services;
using App.Views;
using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace App.Examples
{
    /// <summary>
    /// Exemplo prático de como usar a solução Selenium completa
    /// para extrair dados do portal SC e salvar no banco
    /// </summary>
    public class SeleniumUsageExample
    {
        private readonly ISeleniumNFCeService _seleniumService;
        private readonly INFCeRepository _repository;
        private readonly INFCeApiService _apiService;

        public SeleniumUsageExample()
        {
            _seleniumService = new SeleniumNFCeService();
            _repository = DependencyService.Get<INFCeRepository>();
            _apiService = DependencyService.Get<INFCeApiService>();
        }

        /// <summary>
        /// Exemplo 1: Extração direta com Selenium
        /// </summary>
        public async Task ExemploExtracaoDireta()
        {
            var url = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";

            Debug.WriteLine("🚀 EXEMPLO 1: Extração Direta com Selenium");
            Debug.WriteLine($"URL: {url}");

            try
            {
                // Extrair dados usando Selenium
                var nfce = await _seleniumService.ExtractNFCeFromPortalAsync(url);

                if (nfce != null)
                {
                    Debug.WriteLine("✅ Extração bem-sucedida!");
                    Debug.WriteLine($"📋 Emitente: {nfce.NomeEmitente}");
                    Debug.WriteLine($"📅 Data: {nfce.DataEmissao:dd/MM/yyyy}");
                    Debug.WriteLine($"💰 Valor Total: R$ {nfce.ValorTotal:F2}");
                    Debug.WriteLine($"📦 Itens: {nfce.Itens?.Count ?? 0}");

                    // Listar itens
                    if (nfce.Itens != null)
                    {
                        Debug.WriteLine("\n📋 ITENS EXTRAÍDOS:");
                        foreach (var item in nfce.Itens)
                        {
                            Debug.WriteLine($"  • {item.Descricao}");
                            Debug.WriteLine($"    Código: {item.Codigo} | Qtd: {item.Quantidade:F3} | Valor: R$ {item.ValorTotal:F2}");
                        }
                    }

                    // Salvar no banco
                    await _repository.AddAsync(nfce);
                    Debug.WriteLine("💾 Dados salvos no banco local!");
                }
                else
                {
                    Debug.WriteLine("❌ Falha na extração");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro: {ex.Message}");
            }
        }

        /// <summary>
        /// Exemplo 2: Usando a API integrada (HttpClient + Selenium fallback)
        /// </summary>
        public async Task ExemploApiIntegrada()
        {
            var url = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";

            Debug.WriteLine("\n🔄 EXEMPLO 2: API Integrada (HttpClient + Selenium)");
            Debug.WriteLine($"URL: {url}");

            try
            {
                // Usar a API que tenta HttpClient primeiro, depois Selenium
                var nfce = await _apiService.ConsultarNFCePorQRCodeAsync(url);

                if (nfce != null)
                {
                    Debug.WriteLine("✅ Extração bem-sucedida via API integrada!");
                    Debug.WriteLine($"📋 Emitente: {nfce.NomeEmitente}");
                    Debug.WriteLine($"💰 Valor Total: R$ {nfce.ValorTotal:F2}");
                    Debug.WriteLine($"📦 Itens: {nfce.Itens?.Count ?? 0}");

                    // Verificar método usado (pela categoria dos itens)
                    if (nfce.Itens?.Count > 0)
                    {
                        var primeiroItem = nfce.Itens.First();
                        var metodo = primeiroItem.Categoria?.Contains("Selenium") == true ? "Selenium" : "HttpClient";
                        Debug.WriteLine($"🔧 Método usado: {metodo}");
                    }
                }
                else
                {
                    Debug.WriteLine("❌ Falha na extração via API");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro: {ex.Message}");
            }
        }

        /// <summary>
        /// Exemplo 3: Interface completa com NFCeItemsView
        /// </summary>
        public async Task ExemploInterfaceCompleta(Page parentPage)
        {
            var url = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";

            Debug.WriteLine("\n📱 EXEMPLO 3: Interface Completa");
            Debug.WriteLine($"URL: {url}");

            try
            {
                // Criar e navegar para a view de itens
                // A view automaticamente extrai dados via Selenium
                var itemsView = new NFCeItemsView(nfce: null, url: url);
                
                await parentPage.Navigation.PushAsync(itemsView);
                
                Debug.WriteLine("✅ Navegação para NFCeItemsView concluída!");
                Debug.WriteLine("📱 A view irá:");
                Debug.WriteLine("  • Extrair dados automaticamente via Selenium");
                Debug.WriteLine("  • Exibir interface rica com todos os itens");
                Debug.WriteLine("  • Permitir salvar, compartilhar e exportar");
                Debug.WriteLine("  • Oferecer opção de reextração");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro na navegação: {ex.Message}");
            }
        }

        /// <summary>
        /// Exemplo 4: Processamento em lote de múltiplas URLs
        /// </summary>
        public async Task ExemploProcessamentoLote()
        {
            var urls = new[]
            {
                "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC",
                // Adicionar mais URLs conforme necessário
            };

            Debug.WriteLine("\n📊 EXEMPLO 4: Processamento em Lote");
            Debug.WriteLine($"URLs para processar: {urls.Length}");

            var sucessos = 0;
            var falhas = 0;
            var totalItens = 0;
            var valorTotal = 0m;

            foreach (var url in urls)
            {
                try
                {
                    Debug.WriteLine($"\n🔄 Processando: {url.Substring(0, 50)}...");
                    
                    var nfce = await _seleniumService.ExtractNFCeFromPortalAsync(url);
                    
                    if (nfce != null && nfce.Itens?.Count > 0)
                    {
                        sucessos++;
                        totalItens += nfce.Itens.Count;
                        valorTotal += nfce.ValorTotal;
                        
                        // Salvar no banco
                        await _repository.AddAsync(nfce);
                        
                        Debug.WriteLine($"✅ Sucesso: {nfce.NomeEmitente} - {nfce.Itens.Count} itens - R$ {nfce.ValorTotal:F2}");
                    }
                    else
                    {
                        falhas++;
                        Debug.WriteLine("❌ Falha na extração");
                    }
                }
                catch (Exception ex)
                {
                    falhas++;
                    Debug.WriteLine($"❌ Erro: {ex.Message}");
                }

                // Aguardar entre requisições para não sobrecarregar o servidor
                await Task.Delay(2000);
            }

            Debug.WriteLine("\n📈 RESUMO DO PROCESSAMENTO:");
            Debug.WriteLine($"✅ Sucessos: {sucessos}");
            Debug.WriteLine($"❌ Falhas: {falhas}");
            Debug.WriteLine($"📦 Total de itens: {totalItens}");
            Debug.WriteLine($"💰 Valor total: R$ {valorTotal:F2}");
        }

        /// <summary>
        /// Exemplo 5: Consulta de dados salvos
        /// </summary>
        public async Task ExemploConsultaDados()
        {
            Debug.WriteLine("\n🗄️ EXEMPLO 5: Consulta de Dados Salvos");

            try
            {
                // Estatísticas gerais
                var totalNFCes = await _repository.CountAsync();
                var valorTotalSalvo = await _repository.GetTotalValueAsync();
                
                Debug.WriteLine($"📊 Estatísticas:");
                Debug.WriteLine($"  • Total de NFC-e salvas: {totalNFCes}");
                Debug.WriteLine($"  • Valor total: R$ {valorTotalSalvo:F2}");

                // Buscar todas as NFC-e
                var todasNFCes = await _repository.GetAllAsync();
                
                Debug.WriteLine($"\n📋 Últimas 5 NFC-e:");
                foreach (var nfce in todasNFCes.Take(5))
                {
                    Debug.WriteLine($"  • {nfce.NomeEmitente} - {nfce.DataEmissao:dd/MM/yyyy} - R$ {nfce.ValorTotal:F2}");
                }

                // Buscar por período (último mês)
                var ultimoMes = DateTime.Now.AddMonths(-1);
                var nfcesRecentes = await _repository.GetByDateRangeAsync(ultimoMes, DateTime.Now);
                
                Debug.WriteLine($"\n📅 NFC-e do último mês: {nfcesRecentes.Count}");

                // Buscar por emitente específico
                if (todasNFCes.Any())
                {
                    var primeiroEmitente = todasNFCes.First().NomeEmitente;
                    var nfcesEmitente = await _repository.GetByEmitenteAsync(primeiroEmitente);
                    Debug.WriteLine($"🏪 NFC-e de '{primeiroEmitente}': {nfcesEmitente.Count}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro na consulta: {ex.Message}");
            }
        }

        /// <summary>
        /// Exemplo 6: Configurações avançadas do Selenium
        /// </summary>
        public void ExemploConfiguracaoAvancada()
        {
            Debug.WriteLine("\n⚙️ EXEMPLO 6: Configurações Avançadas do Selenium");

            using var seleniumService = new SeleniumNFCeService();
            
            // As configurações são aplicadas automaticamente no construtor:
            Debug.WriteLine("🔧 Configurações aplicadas:");
            Debug.WriteLine("  • Modo headless (sem interface gráfica)");
            Debug.WriteLine("  • User-agent otimizado para evitar detecção");
            Debug.WriteLine("  • Timeout de 30 segundos");
            Debug.WriteLine("  • Desabilitação de imagens para performance");
            Debug.WriteLine("  • Configurações anti-detecção de bot");
            Debug.WriteLine("  • Janela 1920x1080 para compatibilidade");
            
            Debug.WriteLine("\n📋 Estratégias de extração:");
            Debug.WriteLine("  1. Extração por tabelas HTML");
            Debug.WriteLine("  2. Extração por padrões de texto");
            Debug.WriteLine("  3. Extração por estruturas específicas SC");
            Debug.WriteLine("  4. Contorno automático de validações");
            Debug.WriteLine("  5. Logs detalhados para debugging");
        }

        /// <summary>
        /// Executar todos os exemplos
        /// </summary>
        public async Task ExecutarTodosExemplos(Page parentPage)
        {
            Debug.WriteLine("🎯 EXECUTANDO TODOS OS EXEMPLOS DE USO DO SELENIUM");
            Debug.WriteLine(new string('=', 60));

            try
            {
                await ExemploExtracaoDireta();
                await Task.Delay(1000);

                await ExemploApiIntegrada();
                await Task.Delay(1000);

                await ExemploInterfaceCompleta(parentPage);
                await Task.Delay(1000);

                await ExemploProcessamentoLote();
                await Task.Delay(1000);

                await ExemploConsultaDados();
                await Task.Delay(1000);

                ExemploConfiguracaoAvancada();

                Debug.WriteLine("\n🎉 TODOS OS EXEMPLOS EXECUTADOS COM SUCESSO!");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Erro geral: {ex.Message}");
            }
            finally
            {
                // Limpar recursos
                // ISeleniumNFCeService não implementa IDisposable
                Debug.WriteLine("🧹 Recursos serão limpos pelo GC");
            }
        }
    }

    /// <summary>
    /// Página de exemplo para demonstrar o uso
    /// </summary>
    public class SeleniumExamplePage : ContentPage
    {
        private readonly SeleniumUsageExample _example;

        public SeleniumExamplePage()
        {
            Title = "Exemplos Selenium NFC-e";
            _example = new SeleniumUsageExample();

            Content = new ScrollView
            {
                Content = new StackLayout
                {
                    Padding = 20,
                    Spacing = 15,
                    Children =
                    {
                        new Label
                        {
                            Text = "🚀 Exemplos de Uso do Selenium",
                            FontSize = 24,
                            FontAttributes = FontAttributes.Bold,
                            HorizontalOptions = LayoutOptions.Center
                        },

                        CreateExampleButton("1. Extração Direta", async () => await _example.ExemploExtracaoDireta()),
                        CreateExampleButton("2. API Integrada", async () => await _example.ExemploApiIntegrada()),
                        CreateExampleButton("3. Interface Completa", async () => await _example.ExemploInterfaceCompleta(this)),
                        CreateExampleButton("4. Processamento Lote", async () => await _example.ExemploProcessamentoLote()),
                        CreateExampleButton("5. Consulta Dados", async () => await _example.ExemploConsultaDados()),
                        CreateExampleButton("6. Configurações", () => _example.ExemploConfiguracaoAvancada()),
                        
                        new Button
                        {
                            Text = "🎯 Executar Todos os Exemplos",
                            BackgroundColor = Color.FromArgb("#1e40af"),
                            TextColor = Colors.White,
                            CornerRadius = 8,
                            Padding = new Thickness(0, 15),
                            Command = new Command(async () => await _example.ExecutarTodosExemplos(this))
                        }
                    }
                }
            };
        }

        private Button CreateExampleButton(string text, Action action)
        {
            return new Button
            {
                Text = text,
                BackgroundColor = Color.FromArgb("#10b981"),
                TextColor = Colors.White,
                CornerRadius = 8,
                Padding = new Thickness(0, 12),
                Command = new Command(() =>
                {
                    try
                    {
                        action.Invoke();
                    }
                    catch (Exception ex)
                    {
                        DisplayAlert("Erro", ex.Message, "OK");
                    }
                })
            };
        }

        private Button CreateExampleButton(string text, Func<Task> asyncAction)
        {
            return new Button
            {
                Text = text,
                BackgroundColor = Color.FromArgb("#10b981"),
                TextColor = Colors.White,
                CornerRadius = 8,
                Padding = new Thickness(0, 12),
                Command = new Command(async () =>
                {
                    try
                    {
                        await asyncAction.Invoke();
                    }
                    catch (Exception ex)
                    {
                        await DisplayAlert("Erro", ex.Message, "OK");
                    }
                })
            };
        }
    }
}
