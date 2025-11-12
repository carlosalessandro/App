using App.ViewModels;
using Microsoft.Maui.Controls;
using System;

namespace App.Views.PDV
{
    public partial class NovaVendaPage : ContentPage
    {
        private readonly NovaVendaViewModel _viewModel;

        public NovaVendaPage(NovaVendaViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            BindingContext = _viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel.CarregarDadosCommand.CanExecute(null))
            {
                _viewModel.CarregarDadosCommand.Execute(null);
            }
        }
    }
}
