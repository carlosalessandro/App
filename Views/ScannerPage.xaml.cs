using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;
using ZXing.Net.Maui;

namespace App.Views;

public partial class ScannerPage : ContentPage
{
    public event Action<string>? OnScanResult;

    private bool _isScanning = true;
    private bool _torchOn = false;

    public ScannerPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _isScanning = true;
        CameraView.IsDetecting = true;

        // Verificar permissões de câmera
        CheckCameraPermission();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _isScanning = false;
        CameraView.IsDetecting = false;

        // Desligar flash ao sair
        if (_torchOn)
        {
            CameraView.IsTorchOn = false;
            _torchOn = false;
        }
    }

    private async void CheckCameraPermission()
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
                await DisplayAlert("Permissão Necessária",
                    "É necessário permitir o acesso à câmera para escanear QR Codes.",
                    "OK");
                await Navigation.PopAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao verificar permissões: {ex.Message}");
            await DisplayAlert("Erro",
                "Erro ao acessar a câmera. Verifique as permissões do aplicativo.",
                "OK");
        }
    }

    private async void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
    {
        // Evitar múltiplas detecções
        if (!_isScanning)
            return;

        var barcodes = e.Results;

        if (barcodes == null || barcodes.Length == 0)
            return;

        // Parar de escanear temporariamente
        _isScanning = false;
        CameraView.IsDetecting = false;

        // Pegar o primeiro código detectado
        var firstBarcode = barcodes[0];
        var qrCodeContent = firstBarcode.Value;

        if (string.IsNullOrWhiteSpace(qrCodeContent))
        {
            // Reativar scanner se não houver conteúdo válido
            await Task.Delay(1000);
            _isScanning = true;
            CameraView.IsDetecting = true;
            return;
        }

        // Atualizar UI no thread principal
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                // Mostrar feedback visual
                StatusLabel.Text = "✓ QR Code detectado!";
                StatusLabel.TextColor = Colors.LightGreen;
                StatusLabel.IsVisible = true;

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

                // Disparar evento com o resultado
                OnScanResult?.Invoke(qrCodeContent);

                // Fechar a página
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao processar QR Code: {ex.Message}");

                StatusLabel.Text = "Erro ao processar QR Code";
                StatusLabel.TextColor = Colors.Red;
                StatusLabel.IsVisible = true;

                // Reativar scanner após erro
                await Task.Delay(2000);
                StatusLabel.IsVisible = false;
                _isScanning = true;
                CameraView.IsDetecting = true;
            }
        });
    }

    private void OnTorchClicked(object sender, EventArgs e)
    {
        try
        {
            _torchOn = !_torchOn;
            CameraView.IsTorchOn = _torchOn;

            // Atualizar visual do botão
            TorchButton.BackgroundColor = _torchOn ? Colors.Orange : Color.FromArgb("#3498DB");
            TorchButton.Text = _torchOn ? "💡 Flash Ligado" : "💡 Flash";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao alternar flash: {ex.Message}");
            DisplayAlert("Erro", "Não foi possível ligar/desligar o flash.", "OK");
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        try
        {
            _isScanning = false;
            CameraView.IsDetecting = false;
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao cancelar: {ex.Message}");
        }
    }
}
