using App.Models;
using App.Services;
using App.Views;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace App.ViewModels
{
    public class QRCodeViewModel : INotifyPropertyChanged
    {
        private readonly NFCeService _nfceService;
        private string _qrCodeContent = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _isBusy;
        private NFCe? _currentNFCe;

        public string QRCodeContent
        {
            get => _qrCodeContent;
            set
            {
                if (_qrCodeContent != value)
                {
                    _qrCodeContent = value;
                    OnPropertyChanged();
                    ((Command)ProcessQRCodeCommand).ChangeCanExecute();
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged();
                    ((Command)ProcessQRCodeCommand).ChangeCanExecute();
                }
            }
        }

        public NFCe? CurrentNFCe
        {
            get => _currentNFCe;
            set
            {
                if (_currentNFCe != value)
                {
                    _currentNFCe = value;
                    OnPropertyChanged();
                    ((Command)ViewItemsCommand).ChangeCanExecute();
                }
            }
        }

        public ICommand ProcessQRCodeCommand { get; }
        public ICommand ScanQRCodeCommand { get; }
        public ICommand ViewItemsCommand { get; }

        public QRCodeViewModel(NFCeService nfceService)
        {
            _nfceService = nfceService ?? throw new ArgumentNullException(nameof(nfceService));

            ProcessQRCodeCommand = new Command(
                async () => await ExecuteProcessQRCodeCommand(),
                () => !IsBusy && !string.IsNullOrWhiteSpace(QRCodeContent));

            ScanQRCodeCommand = new Command(
                async () => await ExecuteScanQRCodeCommand());

            ViewItemsCommand = new Command(
                async () => await ExecuteViewItemsCommand(),
                () => CurrentNFCe != null);
        }

        private async Task ExecuteProcessQRCodeCommand()
        {
            if (string.IsNullOrWhiteSpace(QRCodeContent))
            {
                StatusMessage = "⚠️ Por favor, insira o conteúdo do QR Code";
                await Shell.Current.DisplayAlert(
                    "Atenção",
                    "📋 Cole ou digite o conteúdo do QR Code antes de processar.\n\n" +
                    "💡 Dica: Use o botão 'Escanear QRCode' ou 'Colar QR Code de Teste'",
                    "OK");
                return;
            }

            IsBusy = true;
            StatusMessage = "🔄 Processando QR Code... Aguarde.";
            System.Diagnostics.Debug.WriteLine($"===== INICIANDO PROCESSAMENTO =====");
            System.Diagnostics.Debug.WriteLine($"QR Code Content Length: {QRCodeContent?.Length ?? 0}");
            System.Diagnostics.Debug.WriteLine($"QR Code Content: {QRCodeContent?.Substring(0, Math.Min(200, QRCodeContent?.Length ?? 0))}...");
                if (CurrentNFCe != null)
            {
                StatusMessage = "✅ QR Code processado com sucesso!";
                System.Diagnostics.Debug.WriteLine($"NFC-e processada:");
                System.Diagnostics.Debug.WriteLine($"  ID: {CurrentNFCe.Id}");
                System.Diagnostics.Debug.WriteLine($"  CNPJ: {CurrentNFCe.CNPJ}");
                System.Diagnostics.Debug.WriteLine($"  Emitente: {CurrentNFCe.NomeEmitente}");
                System.Diagnostics.Debug.WriteLine($"  Valor: {CurrentNFCe.ValorTotal:C2}");
                System.Diagnostics.Debug.WriteLine($"  Itens: {CurrentNFCe.Itens?.Count ?? 0}");

                // Notificar que a view pode atualizar
                OnPropertyChanged(nameof(CurrentNFCe));
                ((Command)ViewItemsCommand).ChangeCanExecute();

                // Mostrar alerta de sucesso
                await Shell.Current.DisplayAlert(
                    "Sucesso!",
                    $"NFC-e processada com sucesso!\n\n" +
                    $"Emitente: {CurrentNFCe.NomeEmitente}\n" +
                    $"Valor: {CurrentNFCe.ValorTotal:C2}\n" +
                    $"Itens: {CurrentNFCe.Itens?.Count ?? 0}",
                    "OK");
            }

            try
            {
                // Log do serviço sendo usado
                System.Diagnostics.Debug.WriteLine($"Chamando NFCeService.ProcessQRCodeAsync...");

                CurrentNFCe = await _nfceService.ProcessQRCodeAsync(QRCodeContent ?? string.Empty);

                if (CurrentNFCe != null)
                {
                    StatusMessage = "✅ QR Code processado com sucesso!";
                    System.Diagnostics.Debug.WriteLine($"NFC-e processada:");
                    System.Diagnostics.Debug.WriteLine($"  ID: {CurrentNFCe.Id}");
                    System.Diagnostics.Debug.WriteLine($"  CNPJ: {CurrentNFCe.CNPJ}");
                    System.Diagnostics.Debug.WriteLine($"  Emitente: {CurrentNFCe.NomeEmitente}");
                    System.Diagnostics.Debug.WriteLine($"  Valor: {CurrentNFCe.ValorTotal:C2}");
                    System.Diagnostics.Debug.WriteLine($"  Itens: {CurrentNFCe.Itens?.Count ?? 0}");

                    // Notificar que a view pode atualizar
                    OnPropertyChanged(nameof(CurrentNFCe));
                    ((Command)ViewItemsCommand).ChangeCanExecute();

                    // Mostrar alerta de sucesso
                    await Shell.Current.DisplayAlert(
                        "Sucesso!",
                        $"NFC-e processada com sucesso!\n\n" +
                        $"Emitente: {CurrentNFCe.NomeEmitente}\n" +
                        $"Valor: {CurrentNFCe.ValorTotal:C2}\n" +
                        $"Itens: {CurrentNFCe.Itens?.Count ?? 0}",
                        "OK");
                }
                else
                {
                    StatusMessage = "❌ Não foi possível processar o QR Code";
                    System.Diagnostics.Debug.WriteLine($"ERRO: NFCeService retornou NULL");
                    System.Diagnostics.Debug.WriteLine($"QR Code fornecido: {QRCodeContent}");

                    await Shell.Current.DisplayAlert(
                        "❌ Erro ao Processar",
                        "Não foi possível processar o QR Code.\n\n" +
                        "🔍 Possíveis causas:\n" +
                        "• Formato do QR Code inválido\n" +
                        "• Chave de acesso incorreta ou incompleta\n" +
                        "• Problema na conexão com a SEFAZ\n" +
                        "• Serviço da SEFAZ indisponível\n\n" +
                        "💡 O que fazer:\n" +
                        "1. Verifique se o QR Code está completo\n" +
                        "2. Tente escanear novamente\n" +
                        "3. Verifique sua conexão com a internet\n" +
                        "4. Consulte os logs de debug para mais detalhes",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Erro: {ex.Message}";
                CurrentNFCe = null;

                System.Diagnostics.Debug.WriteLine($"===== ERRO NO PROCESSAMENTO =====");
                System.Diagnostics.Debug.WriteLine($"Tipo: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Mensagem: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                    System.Diagnostics.Debug.WriteLine($"Inner StackTrace: {ex.InnerException.StackTrace}");
                }

                // Mensagem de erro mais amigável baseada no tipo de exceção
                var errorMsg = ex.Message;
                var helpText = "";

                if (ex is System.Net.Http.HttpRequestException)
                {
                    helpText = "\n\n🌐 Problema de conexão:\n" +
                              "• Verifique sua conexão com a internet\n" +
                              "• O servidor da SEFAZ pode estar indisponível";
                }
                else if (ex is System.TimeoutException)
                {
                    helpText = "\n\n⏱️ Tempo esgotado:\n" +
                              "• A consulta demorou muito\n" +
                              "• Tente novamente em alguns instantes";
                }
                else if (ex is ArgumentException || ex is FormatException)
                {
                    helpText = "\n\n📋 Formato inválido:\n" +
                              "• O QR Code pode estar incompleto\n" +
                              "• Tente escanear novamente";
                }
                else
                {
                    helpText = "\n\n💡 Sugestões:\n" +
                              "• Verifique o formato do QR Code\n" +
                              "• Consulte os logs de debug\n" +
                              "• Entre em contato com o suporte";
                }

                await Shell.Current.DisplayAlert(
                    "❌ Erro",
                    $"Ocorreu um erro ao processar o QR Code:\n\n" +
                    $"⚠️ {errorMsg}{helpText}",
                    "OK");
            }
            finally
            {
                IsBusy = false;
                System.Diagnostics.Debug.WriteLine($"===== FIM DO PROCESSAMENTO =====");
                System.Diagnostics.Debug.WriteLine($"Status final: {StatusMessage}");
                System.Diagnostics.Debug.WriteLine($"CurrentNFCe é null? {CurrentNFCe == null}");
            }
        }

        private async Task ExecuteScanQRCodeCommand()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[QRCodeViewModel] Abrindo scanner de QR Code...");
                StatusMessage = "📷 Abrindo scanner...";

                // Navegar para a página de scanner
                var scannerPage = new ScannerPage();

                // Registrar o evento para receber o resultado do escaneamento
                scannerPage.OnScanResult += async (result) =>
                {
                    System.Diagnostics.Debug.WriteLine($"[QRCodeViewModel] QR Code escaneado: {result?.Substring(0, Math.Min(100, result?.Length ?? 0))}...");

                    // Atualizar o conteúdo do QR Code com o resultado do escaneamento
                    QRCodeContent = result;
                    StatusMessage = "✅ QR Code capturado! Processando...";

                    // Processar automaticamente o QR Code escaneado
                    await ExecuteProcessQRCodeCommand();
                };

                // Abrir a página de scanner
                var mainPage = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (mainPage?.Navigation != null)
                {
                    await mainPage.Navigation.PushAsync(scannerPage);
                    System.Diagnostics.Debug.WriteLine("[QRCodeViewModel] Scanner aberto com sucesso");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[QRCodeViewModel] ERRO: Navigation é null");
                    StatusMessage = "❌ Erro ao abrir scanner";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Erro ao abrir o scanner: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[QRCodeViewModel] Erro ao abrir scanner: {ex}");
                await Shell.Current.DisplayAlert(
                    "Erro",
                    $"Não foi possível abrir o scanner:\n\n{ex.Message}\n\n" +
                    "Verifique as permissões de câmera do aplicativo.",
                    "OK");
            }
        }

        private async Task ExecuteViewItemsCommand()
        {
            if (CurrentNFCe != null)
            {
                try
                {
                    // Navegar para a página de itens passando o ID da NFCe
                    var parameters = new Dictionary<string, object>
                    {
                        { "NFCeId", CurrentNFCe.Id }
                    };

                    await Shell.Current.GoToAsync("itemlist", parameters);
                }
                catch (Exception ex)
                {
                    StatusMessage = $"Erro ao navegar para itens: {ex.Message}";
                    System.Diagnostics.Debug.WriteLine($"Erro ao navegar: {ex}");
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
