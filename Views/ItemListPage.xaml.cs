using App.ViewModels;
using System;

namespace App.Views;

public partial class ItemListPage : ContentPage
{
    private readonly ItemListViewModel _viewModel;

    public ItemListPage(ItemListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        System.Diagnostics.Debug.WriteLine($"[ItemListPage] OnAppearing chamado");
        System.Diagnostics.Debug.WriteLine($"[ItemListPage] ViewModel NFCeId: {_viewModel.NFCeId}");
        System.Diagnostics.Debug.WriteLine($"[ItemListPage] Items Count: {_viewModel.Items.Count}");

        // Se não houver itens carregados, forçar reload
        if (_viewModel.Items.Count == 0 && !string.IsNullOrEmpty(_viewModel.NFCeId))
        {
            System.Diagnostics.Debug.WriteLine($"[ItemListPage] Forçando reload dos dados...");
            // O LoadNFCeAsync será chamado automaticamente pela propriedade NFCeId
        }
    }
}
