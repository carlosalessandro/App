using App.ViewModels;
using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;

namespace App.Views;

public partial class ItemListWebViewPage : ContentPage
{
    private readonly ItemListWebViewViewModel _viewModel;

    public ItemListWebViewPage(ItemListWebViewViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Debug.WriteLine($"[ItemListWebViewPage] OnAppearing chamado");
        Debug.WriteLine($"[ItemListWebViewPage] ViewModel NFCeId: {_viewModel.NFCeId}");
    }

    private void OnWebViewNavigating(object sender, WebNavigatingEventArgs e)
    {
        Debug.WriteLine($"[ItemListWebViewPage] WebView navegando para: {e.Url}");
        _viewModel.OnWebViewNavigating(e.Url);
    }

    private async void OnWebViewNavigated(object sender, WebNavigatedEventArgs e)
    {
        Debug.WriteLine($"[ItemListWebViewPage] WebView navegação concluída: {e.Url} | Resultado: {e.Result}");

        if (e.Result == WebNavigationResult.Success)
        {
            Debug.WriteLine("[ItemListWebViewPage] Página carregada com sucesso, configurando extração automática...");

            // Aguardar um pouco para a página carregar completamente
            await Task.Delay(2000);

            // Notificar o ViewModel que a página foi carregada
            await _viewModel.OnWebViewNavigated(webView);
        }
        else
        {
            Debug.WriteLine($"[ItemListWebViewPage] Erro na navegação: {e.Result}");
            _viewModel.OnWebViewNavigationFailed(e.Result.ToString());
        }
    }

    // Método helper para injetar JavaScript no WebView
    public async Task<string> ExecuteJavaScriptAsync(string script)
    {
        try
        {
            Debug.WriteLine($"[ItemListWebViewPage] Executando JavaScript: {script.Substring(0, Math.Min(100, script.Length))}...");
            var result = await webView.EvaluateJavaScriptAsync(script);
            Debug.WriteLine($"[ItemListWebViewPage] Resultado JavaScript: {result}");
            return result;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ItemListWebViewPage] Erro ao executar JavaScript: {ex.Message}");
            return null;
        }
    }
}
