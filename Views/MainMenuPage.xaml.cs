using App.ViewModels;

namespace App.Views
{
    public partial class MainMenuPage : ContentPage
    {
        private readonly MainMenuViewModel _viewModel;

        public MainMenuPage(MainMenuViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel.LoadStatisticsCommand.CanExecute(null))
            {
                _viewModel.LoadStatisticsCommand.Execute(null);
            }
        }
    }
}
