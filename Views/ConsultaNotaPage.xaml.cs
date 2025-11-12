using App.ViewModels;
using Microsoft.Maui.Controls;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace App.Views
{
    public partial class ConsultaNotaPage : ContentPage
    {
        public ConsultaNotaViewModel ViewModel { get; }

        public ConsultaNotaPage()
        {
            InitializeComponent();
            ViewModel = new ConsultaNotaViewModel();
            BindingContext = ViewModel;
        }

        public ConsultaNotaPage(string? url = null)
        {
            InitializeComponent();
            ViewModel = new ConsultaNotaViewModel();
            BindingContext = ViewModel;

            // Se uma URL foi fornecida, definir e consultar automaticamente
            if (!string.IsNullOrEmpty(url))
            {
                ViewModel.SetUrl(url);
                _ = Task.Run(async () => await ViewModel.ConsultarNotaAsync());
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            ViewModel?.Dispose();
        }

        private async void OnColarUrlClicked(object sender, EventArgs e)
        {
            try
            {
                var clipboardText = await Clipboard.GetTextAsync();
                
                if (!string.IsNullOrEmpty(clipboardText) && 
                    clipboardText.Contains("sat.sef.sc.gov.br"))
                {
                    ViewModel.UrlConsulta = clipboardText;
                    await DisplayAlert("✅ URL Colada", "URL da área de transferência foi colada com sucesso!", "OK");
                }
                else
                {
                    await DisplayAlert("⚠️ Clipboard", "Não há uma URL válida na área de transferência.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao colar URL: {ex.Message}", "OK");
            }
        }

        private async void OnCompartilharClicked(object sender, EventArgs e)
        {
            try
            {
                if (ViewModel.NotaAtual == null)
                {
                    await DisplayAlert("Aviso", "Nenhuma nota carregada para compartilhar.", "OK");
                    return;
                }

                var dadosNota = ViewModel.ExportarNotaAtual();
                
                await Share.RequestAsync(new ShareTextRequest
                {
                    Text = dadosNota,
                    Title = "Dados da NFC-e"
                });
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao compartilhar: {ex.Message}", "OK");
            }
        }

        private async void OnExportarClicked(object sender, EventArgs e)
        {
            try
            {
                if (ViewModel.NotaAtual == null)
                {
                    await DisplayAlert("Aviso", "Nenhuma nota carregada para exportar.", "OK");
                    return;
                }

                var formats = new[] { "Texto", "JSON", "CSV", "Cancelar" };
                var format = await DisplayActionSheet("Formato de Exportação", "Cancelar", null, formats);

                if (format == "Cancelar" || format == null) return;

                string content = format switch
                {
                    "Texto" => ViewModel.ExportarNotaAtual(),
                    "JSON" => JsonSerializer.Serialize(ViewModel.NotaAtual, new JsonSerializerOptions { WriteIndented = true }),
                    "CSV" => GenerateCsvContent(),
                    _ => ViewModel.ExportarNotaAtual()
                };

                // Copiar para clipboard
                await Clipboard.SetTextAsync(content);
                await DisplayAlert("✅ Exportado", $"Dados exportados em formato {format} e copiados para a área de transferência!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao exportar: {ex.Message}", "OK");
            }
        }

        private async void OnUsarExemploClicked(object sender, EventArgs e)
        {
            try
            {
                var urlExemplo = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";
                
                var confirm = await DisplayAlert("URL de Exemplo", 
                    "Deseja usar a URL de exemplo para testar a consulta?", 
                    "Sim", "Não");
                
                if (confirm)
                {
                    ViewModel.UrlConsulta = urlExemplo;
                    await DisplayAlert("✅ URL Definida", "URL de exemplo definida! Clique em 'Consultar' para testar.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"Erro ao definir exemplo: {ex.Message}", "OK");
            }
        }

        private string GenerateCsvContent()
        {
            if (ViewModel.NotaAtual?.Itens == null) return "";

            var csv = "Descrição,Código,Quantidade,Unidade,Valor Unitário,Valor Total,Categoria\n";
            
            foreach (var item in ViewModel.NotaAtual.Itens)
            {
                csv += $"\"{item.Descricao}\",\"{item.Codigo}\",{item.Quantidade:F3},\"{item.UnidadeMedida}\",{item.ValorUnitario:F2},{item.ValorTotal:F2},\"{item.Categoria}\"\n";
            }

            return csv;
        }

        // Métodos públicos para uso programático
        public async Task ConsultarUrlAsync(string url)
        {
            ViewModel.SetUrl(url);
            await ViewModel.ConsultarNotaAsync();
        }

        public void LimparDados()
        {
            ViewModel.LimparDados();
        }

        public async Task SalvarNotaAsync()
        {
            await ViewModel.SalvarNotaAsync();
        }
    }
}
