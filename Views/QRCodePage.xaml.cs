using App.ViewModels;
using System;

namespace App.Views;

public partial class QRCodePage : ContentPage
{
    private readonly QRCodeViewModel _viewModel;

    public QRCodePage(QRCodeViewModel viewModel)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[QRCodePage] ===== INICIANDO CONSTRUTOR =====");
            InitializeComponent();
            System.Diagnostics.Debug.WriteLine("[QRCodePage] InitializeComponent OK");

            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            System.Diagnostics.Debug.WriteLine("[QRCodePage] ViewModel recebido: " + _viewModel.GetType().Name);

            BindingContext = _viewModel;
            System.Diagnostics.Debug.WriteLine("[QRCodePage] BindingContext configurado");
            System.Diagnostics.Debug.WriteLine("[QRCodePage] ===== CONSTRUTOR CONCLUÍDO =====");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] ERRO NO CONSTRUTOR: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] StackTrace: {ex.StackTrace}");
            throw;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        System.Diagnostics.Debug.WriteLine("[QRCodePage] ===== OnAppearing =====");
        System.Diagnostics.Debug.WriteLine($"[QRCodePage] BindingContext é null? {BindingContext == null}");
        System.Diagnostics.Debug.WriteLine($"[QRCodePage] ViewModel é null? {_viewModel == null}");

        if (_viewModel != null)
        {
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] CurrentNFCe é null? {_viewModel.CurrentNFCe == null}");
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] StatusMessage: {_viewModel.StatusMessage}");
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] IsBusy: {_viewModel.IsBusy}");
        }
    }

    private async void OnTestQRCodeClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[QRCodePage] ===== BOTÃO TESTE CLICADO =====");

            // QR Code de teste REAL - Santa Catarina (SC)
            // Este é um exemplo real de NFC-e da SEFAZ de Santa Catarina
            var qrCodeTeste = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";

            // Outros exemplos de formato que também funcionam:

            // Apenas a chave (44 dígitos)
            // var qrCodeTeste = "42251009477652004779651170000401431910501898";

            // URL completa de São Paulo
            // var qrCodeTeste = "https://www.nfce.fazenda.sp.gov.br/NFCeConsultaPublica/Consulta.aspx?chNFe=35210659960455000156650000999999999999999999";

            // Formato compacto
            // var qrCodeTeste = "http://www.fazenda.sp.gov.br/nfce/consulta?p=35|2|1|1|59960455000156|65000099999999999999999999999999999999999999|01|1|1";

            System.Diagnostics.Debug.WriteLine($"[QRCodePage] QR Code de Teste: {qrCodeTeste}");
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] ViewModel é null? {_viewModel == null}");

            if (_viewModel == null)
            {
                System.Diagnostics.Debug.WriteLine("[QRCodePage] ERRO: ViewModel é null!");
                await DisplayAlert("Erro", "ViewModel não inicializado!", "OK");
                return;
            }

            _viewModel.QRCodeContent = qrCodeTeste;
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] QRCodeContent definido no ViewModel");

            await DisplayAlert("QR Code de Teste",
                "✅ QR Code REAL de Santa Catarina colado!\n\n" +
                "Este é um exemplo autêntico de NFC-e da SEFAZ/SC.\n\n" +
                "📍 Estado: Santa Catarina (SC)\n" +
                "🔑 Chave: 42251009477652004779651170000401431910501898\n\n" +
                "Clique em 'Processar QRCode' para:\n" +
                "• Extrair a chave de acesso\n" +
                "• Consultar na SEFAZ/SC\n" +
                "• Obter dados oficiais da nota\n\n" +
                "💡 A consulta será feita diretamente no portal:\n" +
                "https://sat.sef.sc.gov.br",
                "OK");

            System.Diagnostics.Debug.WriteLine("[QRCodePage] ===== FIM BOTÃO TESTE =====");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] ERRO no OnTestQRCodeClicked: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[QRCodePage] StackTrace: {ex.StackTrace}");
            await DisplayAlert("Erro", $"Erro ao colar QR Code de teste: {ex.Message}", "OK");
        }
    }
}
