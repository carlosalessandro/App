using App.Models;
using App.Services;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace App.Views
{
    public partial class NFCeItemsView : ContentPage
    {
        private NFCe? _nfce;
        private readonly ISeleniumNFCeService _seleniumService;
        private readonly INFCeRepository _repository;
        private string? _originalUrl;

        public NFCeItemsView(NFCe? nfce = null, string? url = null)
        {
            InitializeComponent();
            _nfce = nfce;
            _originalUrl = url;
            
            // Inicializar serviços (assumindo que estão registrados na DI)
            _seleniumService = new SeleniumNFCeService();
            _repository = DependencyService.Get<INFCeRepository>();
            
            LoadNFCeData();
        }

        private void LoadNFCeData()
        {
            if (_nfce != null)
            {
                UpdateHeader();
                LoadItems();
            }
            else if (!string.IsNullOrEmpty(_originalUrl))
            {
                // Se só temos a URL, extrair dados usando Selenium
                ExtractFromUrl();
            }
            else
            {
                ShowNoItemsMessage();
            }
        }

        private void UpdateHeader()
        {
            if (_nfce == null) return;

            EmitenteLabel.Text = string.IsNullOrEmpty(_nfce.NomeEmitente) ? "Emitente não identificado" : _nfce.NomeEmitente;
            DataLabel.Text = $"Data: {_nfce.DataEmissao:dd/MM/yyyy HH:mm}";
            ValorTotalLabel.Text = $"Total: R$ {_nfce.ValorTotal:F2}";
        }

        private void LoadItems()
        {
            if (_nfce?.Itens == null || !_nfce.Itens.Any())
            {
                ShowNoItemsMessage();
                return;
            }

            var items = _nfce.Itens.ToList();
            ItemsCountLabel.Text = $"{items.Count} {(items.Count == 1 ? "item encontrado" : "itens encontrados")}";
            
            // Limpar container
            DynamicItemsContainer.Children.Clear();
            NoItemsMessage.IsVisible = false;

            // Adicionar cada item
            foreach (var item in items)
            {
                var itemView = CreateItemView(item);
                DynamicItemsContainer.Children.Add(itemView);
            }

            Debug.WriteLine($"[NFCeItemsView] ✅ {items.Count} itens carregados na view");
        }

        private View CreateItemView(NFCeItem item)
        {
            var border = new Border
            {
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#e5e7eb"),
                StrokeThickness = 1,
                Padding = 15,
                Margin = new Thickness(0, 4)
            };

            var mainStack = new StackLayout { Spacing = 8 };

            // Cabeçalho do item
            var headerGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };

            var descricaoLabel = new Label
            {
                Text = item.Descricao,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#111827"),
                LineBreakMode = LineBreakMode.WordWrap
            };
            Grid.SetColumn(descricaoLabel, 0);

            var valorTotalLabel = new Label
            {
                Text = $"R$ {item.ValorTotal:F2}",
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#059669"),
                HorizontalOptions = LayoutOptions.End
            };
            Grid.SetColumn(valorTotalLabel, 1);

            headerGrid.Children.Add(descricaoLabel);
            headerGrid.Children.Add(valorTotalLabel);

            // Detalhes do item
            var detailsGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
                },
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto }
                },
                ColumnSpacing = 10,
                RowSpacing = 4
            };

            // Linha 1
            var codigoLabel = new Label
            {
                Text = $"Código: {item.Codigo ?? "N/A"}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6b7280")
            };
            Grid.SetColumn(codigoLabel, 0);
            Grid.SetRow(codigoLabel, 0);

            var categoriaLabel = new Label
            {
                Text = $"Origem: {item.Categoria ?? "N/A"}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6b7280")
            };
            Grid.SetColumn(categoriaLabel, 1);
            Grid.SetRow(categoriaLabel, 0);

            var unidadeLabel = new Label
            {
                Text = $"Unidade: {item.UnidadeMedida ?? "UN"}",
                FontSize = 12,
                TextColor = Color.FromArgb("#6b7280")
            };
            Grid.SetColumn(unidadeLabel, 2);
            Grid.SetRow(unidadeLabel, 0);

            // Linha 2
            var quantidadeLabel = new Label
            {
                Text = $"Qtd: {item.Quantidade:F3}",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#374151")
            };
            Grid.SetColumn(quantidadeLabel, 0);
            Grid.SetRow(quantidadeLabel, 1);

            var valorUnitLabel = new Label
            {
                Text = $"Unit: R$ {item.ValorUnitario:F2}",
                FontSize = 14,
                TextColor = Color.FromArgb("#374151")
            };
            Grid.SetColumn(valorUnitLabel, 1);
            Grid.SetRow(valorUnitLabel, 1);

            var totalCalculado = item.Quantidade * item.ValorUnitario;
            var diferencaLabel = new Label
            {
                Text = Math.Abs(totalCalculado - item.ValorTotal) < 0.01m ? "✓ OK" : "⚠ Dif",
                FontSize = 12,
                TextColor = Math.Abs(totalCalculado - item.ValorTotal) < 0.01m ? Color.FromArgb("#059669") : Color.FromArgb("#dc2626"),
                FontAttributes = FontAttributes.Bold
            };
            Grid.SetColumn(diferencaLabel, 2);
            Grid.SetRow(diferencaLabel, 1);

            detailsGrid.Children.Add(codigoLabel);
            detailsGrid.Children.Add(categoriaLabel);
            detailsGrid.Children.Add(unidadeLabel);
            detailsGrid.Children.Add(quantidadeLabel);
            detailsGrid.Children.Add(valorUnitLabel);
            detailsGrid.Children.Add(diferencaLabel);

            mainStack.Children.Add(headerGrid);
            mainStack.Children.Add(detailsGrid);

            border.Content = mainStack;
            return border;
        }

        private void ShowNoItemsMessage()
        {
            ItemsCountLabel.Text = "0 itens encontrados";
            DynamicItemsContainer.Children.Clear();
            NoItemsMessage.IsVisible = true;
        }

        private async void ExtractFromUrl()
        {
            if (string.IsNullOrEmpty(_originalUrl)) return;

            try
            {
                ShowLoading("Extraindo dados com Selenium...");

                Debug.WriteLine($"[NFCeItemsView] 🚀 Iniciando extração Selenium para: {_originalUrl}");

                _nfce = await _seleniumService.ExtractNFCeFromPortalAsync(_originalUrl);

                HideLoading();

                if (_nfce != null)
                {
                    Debug.WriteLine($"[NFCeItemsView] ✅ Extração concluída: {_nfce.Itens?.Count ?? 0} itens");
                    UpdateHeader();
                    LoadItems();
                }
                else
                {
                    Debug.WriteLine("[NFCeItemsView] ❌ Falha na extração");
                    await DisplayAlert("Erro", "Não foi possível extrair os dados da nota fiscal usando Selenium.", "OK");
                    ShowNoItemsMessage();
                }
            }
            catch (Exception ex)
            {
                HideLoading();
                Debug.WriteLine($"[NFCeItemsView] ❌ Erro na extração: {ex.Message}");
                await DisplayAlert("Erro", $"Erro durante a extração:\n{ex.Message}", "OK");
                ShowNoItemsMessage();
            }
        }

        private async void OnActionsButtonClicked(object sender, EventArgs e)
        {
            var actions = new[] { "Reextrair Dados", "Ver HTML Original", "Configurações", "Cancelar" };
            var action = await DisplayActionSheet("Ações", "Cancelar", null, actions);

            switch (action)
            {
                case "Reextrair Dados":
                    await ReextractData();
                    break;
                case "Ver HTML Original":
                    await ShowOriginalHtml();
                    break;
                case "Configurações":
                    await ShowSettings();
                    break;
            }
        }

        private async void OnRefreshButtonClicked(object sender, EventArgs e)
        {
            await ReextractData();
        }

        private async void OnRetryButtonClicked(object sender, EventArgs e)
        {
            await ReextractData();
        }

        private async void OnSaveButtonClicked(object sender, EventArgs e)
        {
            if (_nfce == null)
            {
                await DisplayAlert("Aviso", "Nenhum dado para salvar.", "OK");
                return;
            }

            try
            {
                ShowLoading("Salvando dados...");

                // Salvar no repositório
                await _repository.AddAsync(_nfce);

                HideLoading();
                await DisplayAlert("Sucesso", "✅ Dados salvos com sucesso!", "OK");
            }
            catch (Exception ex)
            {
                HideLoading();
                Debug.WriteLine($"[NFCeItemsView] Erro ao salvar: {ex.Message}");
                await DisplayAlert("Erro", $"Erro ao salvar:\n{ex.Message}", "OK");
            }
        }

        private async void OnShareButtonClicked(object sender, EventArgs e)
        {
            if (_nfce?.Itens == null || !_nfce.Itens.Any())
            {
                await DisplayAlert("Aviso", "Nenhum item para compartilhar.", "OK");
                return;
            }

            try
            {
                var shareText = GenerateShareText();
                await Share.RequestAsync(new ShareTextRequest
                {
                    Text = shareText,
                    Title = "Itens da NFC-e"
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NFCeItemsView] Erro ao compartilhar: {ex.Message}");
                await DisplayAlert("Erro", "Erro ao compartilhar dados.", "OK");
            }
        }

        private async void OnExportButtonClicked(object sender, EventArgs e)
        {
            if (_nfce?.Itens == null || !_nfce.Itens.Any())
            {
                await DisplayAlert("Aviso", "Nenhum item para exportar.", "OK");
                return;
            }

            var formats = new[] { "CSV", "JSON", "TXT", "Cancelar" };
            var format = await DisplayActionSheet("Formato de Exportação", "Cancelar", null, formats);

            if (format != "Cancelar" && format != null)
            {
                await ExportData(format);
            }
        }

        private async Task ReextractData()
        {
            if (string.IsNullOrEmpty(_originalUrl))
            {
                await DisplayAlert("Erro", "URL original não disponível para reextração.", "OK");
                return;
            }

            var confirm = await DisplayAlert("Confirmar", "Deseja reextrair os dados? Isso pode demorar alguns segundos.", "Sim", "Não");
            if (confirm)
            {
                ExtractFromUrl();
            }
        }

        private async Task ShowOriginalHtml()
        {
            // Implementar visualização do HTML original
            await DisplayAlert("HTML Original", "Funcionalidade em desenvolvimento.", "OK");
        }

        private async Task ShowSettings()
        {
            // Implementar configurações do Selenium
            await DisplayAlert("Configurações", "Funcionalidade em desenvolvimento.", "OK");
        }

        private string GenerateShareText()
        {
            if (_nfce == null) return "";

            var text = $"📋 NFC-e - {_nfce.NomeEmitente}\n";
            text += $"📅 Data: {_nfce.DataEmissao:dd/MM/yyyy}\n";
            text += $"💰 Total: R$ {_nfce.ValorTotal:F2}\n\n";
            text += $"📦 ITENS ({_nfce.Itens?.Count ?? 0}):\n";

            if (_nfce.Itens != null)
            {
                foreach (var item in _nfce.Itens)
                {
                    text += $"• {item.Descricao}\n";
                    text += $"  Qtd: {item.Quantidade:F3} | Unit: R$ {item.ValorUnitario:F2} | Total: R$ {item.ValorTotal:F2}\n\n";
                }
            }

            text += "Extraído com NFCe Scanner App";
            return text;
        }

        private async Task ExportData(string format)
        {
            try
            {
                ShowLoading($"Exportando para {format}...");

                string content = format switch
                {
                    "CSV" => GenerateCsvContent(),
                    "JSON" => GenerateJsonContent(),
                    "TXT" => GenerateShareText(),
                    _ => GenerateShareText()
                };

                var fileName = $"nfce_{DateTime.Now:yyyyMMdd_HHmmss}.{format.ToLower()}";
                
                // Salvar arquivo (implementação específica da plataforma necessária)
                // Por enquanto, apenas copiar para clipboard
                await Clipboard.SetTextAsync(content);

                HideLoading();
                await DisplayAlert("Exportação", $"Dados copiados para a área de transferência!\n\nFormato: {format}", "OK");
            }
            catch (Exception ex)
            {
                HideLoading();
                Debug.WriteLine($"[NFCeItemsView] Erro na exportação: {ex.Message}");
                await DisplayAlert("Erro", "Erro durante a exportação.", "OK");
            }
        }

        private string GenerateCsvContent()
        {
            var csv = "Descrição,Código,Quantidade,Unidade,Valor Unitário,Valor Total,Categoria\n";
            
            if (_nfce?.Itens != null)
            {
                foreach (var item in _nfce.Itens)
                {
                    csv += $"\"{item.Descricao}\",\"{item.Codigo}\",{item.Quantidade:F3},\"{item.UnidadeMedida}\",{item.ValorUnitario:F2},{item.ValorTotal:F2},\"{item.Categoria}\"\n";
                }
            }

            return csv;
        }

        private string GenerateJsonContent()
        {
            return System.Text.Json.JsonSerializer.Serialize(_nfce, new System.Text.Json.JsonSerializerOptions 
            { 
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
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

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            
            // Limpar recursos do Selenium
            // ISeleniumNFCeService não implementa IDisposable
            // Recursos serão limpos automaticamente pelo GC
            Debug.WriteLine("[NFCeItemsView] Recursos Selenium serão limpos pelo GC");
        }
    }
}
