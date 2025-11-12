using App.Converters;
using App.Database;
using App.Services;
using App.ViewModels;
using App.Views;
using ZXing.Net.Maui.Controls;
using Microsoft.Extensions.Logging;

namespace App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Registrar DbContext
            builder.Services.AddSingleton<DatabaseContext>();
            builder.Services.AddSingleton<global::App.Database.AppDbContext>();

            // Registrar serviços (Singleton para serviços que mantêm estado)
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<ConfigService>();
            builder.Services.AddSingleton<IChatGPTService, ChatGPTService>();
            builder.Services.AddSingleton<IMLService, MLService>();

            // Registrar serviços de NFC-e
            builder.Services.AddSingleton<INFCeApiService, NFCeApiService>();
            builder.Services.AddSingleton<NFCeService>();
            builder.Services.AddSingleton<IWebViewExtractionService, WebViewExtractionService>();

            // Registrar AppShell
            builder.Services.AddSingleton<AppShell>();

            // Registrar páginas (Transient para criar nova instância a cada navegação)
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<QRCodePage>();
            builder.Services.AddTransient<ItemListPage>();
            builder.Services.AddTransient<ItemListWebViewPage>();
            builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<ScannerPage>();
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<ConfigPage>();

            // Registrar ViewModels (Transient para criar nova instância)
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<QRCodeViewModel>();
            builder.Services.AddTransient<ItemListViewModel>();
            builder.Services.AddTransient<ItemListWebViewViewModel>();
            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<MainMenuViewModel>();
            builder.Services.AddTransient<ConfigViewModel>();
            builder.Services.AddTransient<ScannerViewModel>();
            builder.Services.AddTransient<ConsultaNotaViewModel>();
            builder.Services.AddTransient<NovaVendaViewModel>();

            // Registrar conversores para recursos globais
            builder.Services.AddSingleton<InverseBoolConverter>();
            builder.Services.AddSingleton<StringNotEmptyConverter>();
            builder.Services.AddSingleton<ObjectNotNullConverter>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
