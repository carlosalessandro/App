using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;

namespace App.ViewModels
{
    public class ScannerViewModel : BaseViewModel
    {
        private bool _isScanning = true;
        private bool _torchOn = false;
        private string _statusMessage = "Posicione o QR Code na área de captura";
        private bool _isDetecting = true;

        public ScannerViewModel()
        {
            Title = "Scanner QR Code";
            
            TorchCommand = new RelayCommand(ToggleTorch);
            CancelCommand = new AsyncRelayCommand(CancelScanningAsync);
        }

        #region Properties

        public bool IsScanning
        {
            get => _isScanning;
            set => SetProperty(ref _isScanning, value);
        }

        public bool TorchOn
        {
            get => _torchOn;
            set => SetProperty(ref _torchOn, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsDetecting
        {
            get => _isDetecting;
            set => SetProperty(ref _isDetecting, value);
        }

        public string TorchButtonText => TorchOn ? "💡 Flash Ligado" : "💡 Flash";
        public Color TorchButtonColor => TorchOn ? Colors.Orange : Color.FromArgb("#3498DB");

        #endregion

        #region Commands

        public ICommand TorchCommand { get; }
        public ICommand CancelCommand { get; }

        #endregion

        #region Methods

        public void StartScanning()
        {
            IsScanning = true;
            IsDetecting = true;
            StatusMessage = "Posicione o QR Code na área de captura";
        }

        public void StopScanning()
        {
            IsScanning = false;
            IsDetecting = false;
            
            // Desligar flash ao parar
            if (TorchOn)
            {
                TorchOn = false;
                OnPropertyChanged(nameof(TorchButtonText));
                OnPropertyChanged(nameof(TorchButtonColor));
            }
        }

        public async Task<bool> CheckCameraPermissionAsync()
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.Camera>();
                }

                if (status != PermissionStatus.Granted)
                {
                    StatusMessage = "Permissão de câmera necessária";
                    ErrorMessage = "É necessário permitir o acesso à câmera para escanear QR Codes.";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                StatusMessage = "Erro ao acessar câmera";
                ErrorMessage = "Erro ao acessar a câmera. Verifique as permissões do aplicativo.";
                await OnErrorOccurred(ex);
                return false;
            }
        }

        public async Task ProcessQRCodeAsync(string qrCodeContent)
        {
            if (string.IsNullOrWhiteSpace(qrCodeContent))
            {
                StatusMessage = "QR Code inválido";
                await Task.Delay(1000);
                StatusMessage = "Posicione o QR Code na área de captura";
                return;
            }

            try
            {
                // Parar scanning temporariamente
                StopScanning();

                // Mostrar feedback visual
                StatusMessage = "✓ QR Code detectado!";

                // Vibrar se disponível
                try
                {
                    var vibration = TimeSpan.FromMilliseconds(200);
                    Vibration.Default.Vibrate(vibration);
                }
                catch
                {
                    // Vibração não suportada ou sem permissão
                }

                // Pequeno delay para feedback visual
                await Task.Delay(500);

                // Navegar para a página de consulta com a URL
                await Shell.Current.GoToAsync($"//consulta-nota?url={Uri.EscapeDataString(qrCodeContent)}");
            }
            catch (Exception ex)
            {
                StatusMessage = "Erro ao processar QR Code";
                ErrorMessage = $"Erro ao processar QR Code: {ex.Message}";
                await OnErrorOccurred(ex);

                // Reativar scanner após erro
                await Task.Delay(2000);
                StartScanning();
            }
        }

        private void ToggleTorch()
        {
            try
            {
                TorchOn = !TorchOn;
                OnPropertyChanged(nameof(TorchButtonText));
                OnPropertyChanged(nameof(TorchButtonColor));
            }
            catch (Exception ex)
            {
                ErrorMessage = "Não foi possível ligar/desligar o flash.";
                _ = OnErrorOccurred(ex);
            }
        }

        private async Task CancelScanningAsync()
        {
            try
            {
                StopScanning();
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                await OnErrorOccurred(ex);
            }
        }

        #endregion
    }
}
