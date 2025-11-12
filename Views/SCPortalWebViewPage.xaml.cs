using App.Models;
using App.Services;
using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics;

namespace App.Views
{
    public partial class SCPortalWebViewPage : ContentPage
    {
        private readonly ISCPortalWebViewService _scPortalService;
        private NFCe? _extractedNFCe;

        public SCPortalWebViewPage()
        {
            InitializeComponent();
            _scPortalService = new SCPortalWebViewService();
            
            // Configurar eventos do WebView
            MainWebView.Navigating += OnWebViewNavigating;
            MainWebView.Navigated += OnWebViewNavigated;
        }

        private async void OnLoadButtonClicked(object sender, EventArgs e)
        {
            var url = UrlEntry.Text?.Trim();
            if (string.IsNullOrEmpty(url))
            {
                await DisplayAlert("Erro", "Por favor, insira uma URL válida.", "OK");
                return;
            }

            if (!url.Contains("sat.sef.sc.gov.br"))
            {
                await DisplayAlert("Aviso", "Esta página é otimizada para o portal de Santa Catarina.", "OK");
            }

            await LoadUrlWithProgress(url);
        }

        private async void OnExtractButtonClicked(object sender, EventArgs e)
        {
            try
            {
                ShowLoading("Extraindo dados da nota fiscal...");

                var url = UrlEntry.Text?.Trim();
                if (string.IsNullOrEmpty(url))
                {
                    await DisplayAlert("Erro", "URL não informada.", "OK");
                    return;
                }

                Debug.WriteLine("[SCPortalWebViewPage] Iniciando extração de dados...");

                // Usar o serviço especializado para extrair dados
                _extractedNFCe = await _scPortalService.ExtractNFCeFromSCPortalAsync(MainWebView, url);

                HideLoading();

                if (_extractedNFCe != null)
                {
                    var itemCount = _extractedNFCe.Itens?.Count ?? 0;
                    var message = $"✅ Dados extraídos com sucesso!\n\n" +
                                 $"📋 Emitente: {_extractedNFCe.NomeEmitente}\n" +
                                 $"📅 Data: {_extractedNFCe.DataEmissao:dd/MM/yyyy}\n" +
                                 $"💰 Valor Total: R$ {_extractedNFCe.ValorTotal:F2}\n" +
                                 $"📦 Itens: {itemCount}";

                    await DisplayAlert("Sucesso", message, "OK");

                    // Habilitar botão de visualizar dados
                    ViewDataButton.IsEnabled = true;
                }
                else
                {
                    await DisplayAlert("Erro", "❌ Não foi possível extrair os dados da nota fiscal.\n\nVerifique se a página carregou completamente e tente novamente.", "OK");
                }
            }
            catch (Exception ex)
            {
                HideLoading();
                Debug.WriteLine($"[SCPortalWebViewPage] Erro na extração: {ex.Message}");
                await DisplayAlert("Erro", $"Erro durante a extração:\n{ex.Message}", "OK");
            }
        }

        private async void OnViewDataButtonClicked(object sender, EventArgs e)
        {
            if (_extractedNFCe == null)
            {
                await DisplayAlert("Aviso", "Nenhum dado foi extraído ainda. Clique em 'Extrair Dados' primeiro.", "OK");
                return;
            }

            try
            {
                // Criar página de detalhes dos dados extraídos
                var detailsPage = new SCDataDetailsPage(_extractedNFCe);
                await Navigation.PushAsync(detailsPage);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewPage] Erro ao abrir detalhes: {ex.Message}");
                
                // Fallback: mostrar dados em um alert
                var itemsList = "";
                if (_extractedNFCe.Itens != null)
                {
                    foreach (var item in _extractedNFCe.Itens)
                    {
                        itemsList += $"• {item.Descricao} - R$ {item.ValorTotal:F2}\n";
                    }
                }

                var details = $"📋 DADOS EXTRAÍDOS\n\n" +
                             $"Emitente: {_extractedNFCe.NomeEmitente}\n" +
                             $"Data: {_extractedNFCe.DataEmissao:dd/MM/yyyy}\n" +
                             $"Valor Total: R$ {_extractedNFCe.ValorTotal:F2}\n\n" +
                             $"ITENS:\n{itemsList}";

                await DisplayAlert("Dados Extraídos", details, "OK");
            }
        }

        private async void OnClearButtonClicked(object sender, EventArgs e)
        {
            var result = await DisplayAlert("Confirmar", "Deseja limpar todos os dados?", "Sim", "Não");
            if (result)
            {
                UrlEntry.Text = "";
                MainWebView.Source = "about:blank";
                _extractedNFCe = null;
                ViewDataButton.IsEnabled = false;
            }
        }

        private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
        {
            Debug.WriteLine($"[SCPortalWebViewPage] Navegando para: {e.Url}");
            ShowLoading("Carregando página...");
        }

        private void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
        {
            Debug.WriteLine($"[SCPortalWebViewPage] Navegação concluída: {e.Url} - Resultado: {e.Result}");
            HideLoading();

            if (e.Result != WebNavigationResult.Success)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await DisplayAlert("Erro de Navegação", $"Não foi possível carregar a página.\nResultado: {e.Result}", "OK");
                });
            }
        }

        private async Task LoadUrlWithProgress(string url)
        {
            try
            {
                ShowLoading("Carregando página...");
                
                // Usar o serviço para navegação controlada
                var success = await _scPortalService.NavigateAndWaitForLoadAsync(MainWebView, url);
                
                HideLoading();

                if (!success)
                {
                    await DisplayAlert("Erro", "Timeout ou falha ao carregar a página.", "OK");
                }
            }
            catch (Exception ex)
            {
                HideLoading();
                Debug.WriteLine($"[SCPortalWebViewPage] Erro ao carregar URL: {ex.Message}");
                await DisplayAlert("Erro", $"Erro ao carregar a página:\n{ex.Message}", "OK");
            }
        }

        private void ShowLoading(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                LoadingLabel.Text = message;
                LoadingOverlay.IsVisible = true;
            });
        }

        private void HideLoading()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                LoadingOverlay.IsVisible = false;
            });
        }
    }

    /// <summary>
    /// Página para exibir os detalhes dos dados extraídos
    /// </summary>
    public class SCDataDetailsPage : ContentPage
    {
        public SCDataDetailsPage(NFCe nfce)
        {
            Title = "Dados da NFC-e";
            BackgroundColor = Colors.White;

            var scrollView = new ScrollView
            {
                Content = new StackLayout
                {
                    Padding = 20,
                    Spacing = 15,
                    Children =
                    {
                        // Header
                        new Label
                        {
                            Text = "📋 Dados da Nota Fiscal",
                            FontSize = 24,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#1e40af"),
                            HorizontalOptions = LayoutOptions.Center
                        },

                        // Dados básicos
                        CreateInfoSection("Informações Básicas", new[]
                        {
                            $"Emitente: {nfce.NomeEmitente}",
                            $"Data de Emissão: {nfce.DataEmissao:dd/MM/yyyy HH:mm}",
                            $"Valor Total: R$ {nfce.ValorTotal:F2}",
                            $"UF: {nfce.UF ?? "SC"}",
                            $"Chave de Acesso: {nfce.ChaveAcesso ?? "N/A"}"
                        }),

                        // Itens
                        CreateItemsSection(nfce.Itens?.ToList() ?? new List<NFCeItem>())
                    }
                }
            };

            Content = scrollView;
        }

        private View CreateInfoSection(string title, string[] infos)
        {
            var stackLayout = new StackLayout { Spacing = 8 };
            
            stackLayout.Children.Add(new Label
            {
                Text = title,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#374151"),
                Margin = new Thickness(0, 10, 0, 5)
            });

            foreach (var info in infos)
            {
                stackLayout.Children.Add(new Label
                {
                    Text = info,
                    FontSize = 14,
                    TextColor = Color.FromArgb("#6b7280"),
                    Margin = new Thickness(10, 0, 0, 0)
                });
            }

            return new Border
            {
                Stroke = new SolidColorBrush(Color.FromArgb("#e5e7eb")),
                StrokeThickness = 1,
                BackgroundColor = Color.FromArgb("#f9fafb"),
                Padding = 15,
                Content = stackLayout
            };
        }

        private View CreateItemsSection(List<NFCeItem> items)
        {
            var stackLayout = new StackLayout { Spacing = 10 };
            
            stackLayout.Children.Add(new Label
            {
                Text = $"📦 Itens da Nota ({items.Count})",
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#374151"),
                Margin = new Thickness(0, 10, 0, 5)
            });

            if (items.Count == 0)
            {
                stackLayout.Children.Add(new Label
                {
                    Text = "Nenhum item foi extraído.",
                    FontSize = 14,
                    TextColor = Color.FromArgb("#9ca3af"),
                    FontAttributes = FontAttributes.Italic,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(0, 20)
                });
            }
            else
            {
                foreach (var item in items)
                {
                    stackLayout.Children.Add(CreateItemCard(item));
                }
            }

            return new Border
            {
                Stroke = new SolidColorBrush(Color.FromArgb("#e5e7eb")),
                StrokeThickness = 1,
                BackgroundColor = Color.FromArgb("#f9fafb"),
                Padding = 15,
                Content = stackLayout
            };
        }

        private View CreateItemCard(NFCeItem item)
        {
            // Título do item
            var titleLabel = new Label
            {
                Text = item.Descricao,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#111827")
            };

            // Grid para código e categoria
            var metaGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };

            var codeLabel = new Label
            {
                Text = $"Código: {item.Codigo}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6b7280")
            };

            var categoryLabel = new Label
            {
                Text = $"Categoria: {item.Categoria}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6b7280")
            };

            metaGrid.Children.Add(codeLabel);
            Grid.SetColumn(codeLabel, 0);
            metaGrid.Children.Add(categoryLabel);
            Grid.SetColumn(categoryLabel, 1);

            // Grid para quantidade, unitário e total
            var valuesGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };

            var qtyLabel = new Label
            {
                Text = $"Qtd: {item.Quantidade:F3}",
                FontSize = 14,
                TextColor = Color.FromArgb("#374151")
            };

            var unitLabel = new Label
            {
                Text = $"Unit: R$ {item.ValorUnitario:F2}",
                FontSize = 14,
                TextColor = Color.FromArgb("#374151")
            };

            var totalLabel = new Label
            {
                Text = $"Total: R$ {item.ValorTotal:F2}",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#059669")
            };

            valuesGrid.Children.Add(qtyLabel);
            Grid.SetColumn(qtyLabel, 0);
            valuesGrid.Children.Add(unitLabel);
            Grid.SetColumn(unitLabel, 1);
            valuesGrid.Children.Add(totalLabel);
            Grid.SetColumn(totalLabel, 2);

            return new Border
            {
                Stroke = new SolidColorBrush(Color.FromArgb("#d1d5db")),
                StrokeThickness = 1,
                BackgroundColor = Colors.White,
                Padding = 12,
                Margin = new Thickness(0, 5),
                Content = new StackLayout
                {
                    Spacing = 5,
                    Children = { titleLabel, metaGrid, valuesGrid }
                }
            };
        }
    }
}
