using App.Database;
using Microsoft.Extensions.DependencyInjection;

namespace App
{
    public partial class App : Application
    {
        public App(DatabaseContext databaseContext)
        {
            InitializeComponent();
            
            // Inicializar o banco de dados de forma assíncrona
            InitializeDatabaseAsync(databaseContext);
        }

        private async void InitializeDatabaseAsync(DatabaseContext databaseContext)
        {
            try
            {
                await databaseContext.InitializeDefaultUserAsync();
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao inicializar banco de dados: {ex.Message}");
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var appShell = Handler?.MauiContext?.Services.GetRequiredService<AppShell>();
            return new Window(appShell ?? new AppShell());
        }
    }
}
