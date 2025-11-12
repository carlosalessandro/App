using App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;

namespace App.ViewModels
{
    public partial class MainMenuViewModel : BaseViewModel
    {
        private readonly NFCeService _nfceService;

        [ObservableProperty]
        private int _totalVendas;

        [ObservableProperty]
        private int _totalNFCe;

        [ObservableProperty]
        private int _totalProdutos;

        public MainMenuViewModel(NFCeService nfceService)
        {
            _nfceService = nfceService ?? throw new ArgumentNullException(nameof(nfceService));
            Title = "Menu Principal";

            // Carregar estatísticas iniciais
            _ = Task.Run(async () => await LoadStatisticsAsync());
        }

        [RelayCommand]
        private async Task LoadStatisticsAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                // Carregar estatísticas reais
                var notas = await _nfceService.GetAllNFCesAsync();
                TotalNFCe = notas?.Count ?? 0;
                
                // TODO: Implementar com repositórios reais quando disponíveis
                TotalVendas = 0; // await _vendaRepository.CountAsync()
                TotalProdutos = 0; // await _produtoRepository.CountAsync()
            });
        }

        [RelayCommand]
        private async Task ExecuteNovaVenda()
        {
            await Shell.Current.GoToAsync("//pdv/nova-venda");
        }

        [RelayCommand]
        private async Task ExecuteProdutos()
        {
            // TODO: Implementar navegação para produtos
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Em Desenvolvimento", "Página de produtos em desenvolvimento.", "OK");
        }

        [RelayCommand]
        private async Task ExecuteClientes()
        {
            // TODO: Implementar navegação para clientes
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Em Desenvolvimento", "Página de clientes em desenvolvimento.", "OK");
        }

        [RelayCommand]
        private async Task ExecuteVendas()
        {
            // TODO: Implementar navegação para vendas
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Em Desenvolvimento", "Página de vendas em desenvolvimento.", "OK");
        }

        [RelayCommand]
        private async Task ExecuteRelatorios()
        {
            // TODO: Implementar navegação para relatórios
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Em Desenvolvimento", "Página de relatórios em desenvolvimento.", "OK");
        }

        [RelayCommand]
        private async Task ExecuteEscanearQR()
        {
            await Shell.Current.GoToAsync("//scanner");
        }

        [RelayCommand]
        private async Task ExecutePortalSC()
        {
            await Shell.Current.GoToAsync("//consulta-nota");
        }

        [RelayCommand]
        private async Task ExecuteInserirURL()
        {
            var mainPage = GetMainPage();
            if (mainPage == null) return;

            var url = await mainPage.DisplayPromptAsync("Inserir URL", 
                "Cole aqui a URL da NFC-e:", "OK", "Cancelar", 
                "https://sat.sef.sc.gov.br/nfce/consulta?p=...", -1, Keyboard.Url);
            
            if (!string.IsNullOrEmpty(url))
            {
                await Shell.Current.GoToAsync($"//consulta-nota?url={Uri.EscapeDataString(url)}");
            }
        }

        [RelayCommand]
        private async Task ExecuteHistoricoNFCe()
        {
            // TODO: Implementar página de histórico de NFC-e
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Em Desenvolvimento", "Página de histórico NFC-e em desenvolvimento.", "OK");
        }

        [RelayCommand]
        private async Task ExecuteEstatisticasNFCe()
        {
            await Shell.Current.GoToAsync("//dashboard");
        }

        [RelayCommand]
        private async Task ExecuteBackup()
        {
            var mainPage = GetMainPage();
            if (mainPage == null) return;

            var confirm = await mainPage.DisplayAlert("Backup", "Deseja fazer backup dos dados?", "Sim", "Não");
            
            if (confirm)
            {
                // TODO: Implementar backup
                await mainPage.DisplayAlert("Backup", "Funcionalidade de backup em desenvolvimento.", "OK");
            }
        }

        [RelayCommand]
        private async Task ExecuteExportar()
        {
            var mainPage = GetMainPage();
            if (mainPage == null) return;

            var formats = new[] { "CSV", "JSON", "Excel", "Cancelar" };
            var format = await mainPage.DisplayActionSheet("Formato de Exportação", "Cancelar", null, formats);
            
            if (format != "Cancelar" && format != null)
            {
                // TODO: Implementar exportação
                await mainPage.DisplayAlert("Exportar", $"Exportação em formato {format} em desenvolvimento.", "OK");
            }
        }

        [RelayCommand]
        private async Task ExecuteConfiguracoes()
        {
            await Shell.Current.GoToAsync("//config");
        }

        [RelayCommand]
        private async Task ExecuteSobre()
        {
            var sobre = "NFCe Scanner v1.0\n\n" +
                       "Sistema completo de gestão de NFC-e e PDV\n\n" +
                       "Funcionalidades:\n" +
                       "• Scanner de QR Code\n" +
                       "• Extração via Selenium\n" +
                       "• PDV completo\n" +
                       "• Gestão de produtos e clientes\n" +
                       "• Relatórios e estatísticas\n\n" +
                       "Desenvolvido com .NET MAUI";
            
            var mainPage = GetMainPage();
            if (mainPage != null)
                await mainPage.DisplayAlert("Sobre", sobre, "OK");
        }

        [RelayCommand]
        private async Task ExecuteIconesExample()
        {
            await Shell.Current.GoToAsync("//examples/icons");
        }

        [RelayCommand]
        private async Task ExecuteSeleniumExample()
        {
            await Shell.Current.GoToAsync("//examples/selenium");
        }

        /// <summary>
        /// Helper method to get the main page safely, avoiding obsolete Application.Current.MainPage
        /// </summary>
        private Page? GetMainPage()
        {
            try
            {
                if (Application.Current?.Windows?.Count > 0)
                {
                    return Application.Current.Windows[0]?.Page;
                }
                
                // Fallback to the deprecated property if needed
#pragma warning disable CS0618 // Type or member is obsolete
                return Application.Current?.MainPage;
#pragma warning restore CS0618 // Type or member is obsolete
            }
            catch
            {
                return null;
            }
        }
    }
}
