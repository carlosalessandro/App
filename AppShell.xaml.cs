using App.Services;
using App.Views;
using System.Windows.Input;

namespace App
{
    public partial class AppShell : Shell
    {
        private readonly AuthService? _authService;

        public AppShell() : this(null)
        {

        }

        public AppShell(AuthService? authService)
        {
            InitializeComponent();

            _authService = authService;

            // Registrar rotas para navegação
            Routing.RegisterRoute("login", typeof(LoginPage));
            Routing.RegisterRoute("qrcode", typeof(QRCodePage));
            Routing.RegisterRoute("itemlist", typeof(ItemListPage));
            Routing.RegisterRoute("itemlistwebview", typeof(ItemListWebViewPage));
            Routing.RegisterRoute("settings", typeof(SettingsPage));
            Routing.RegisterRoute("dashboard", typeof(DashboardPage));
            Routing.RegisterRoute("config", typeof(ConfigPage));

            // Comando para logout
            BindingContext = this;
        }

        public ICommand LogoutCommand => new Command(async () =>
        {
            try
            {
                if (_authService != null)
                {
                    _authService.Logout();
                }
                await Shell.Current.GoToAsync("//login");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro no logout: {ex.Message}");
                await Shell.Current.DisplayAlert("Erro", "Ocorreu um erro ao fazer logout", "OK");
            }
        });
    }
}
