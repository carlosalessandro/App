using Microsoft.Maui.Controls;

namespace App.Helpers
{
    /// <summary>
    /// Helper class para facilitar o uso dos ícones do app
    /// Centraliza todas as referências de ícones SVG relacionados a NFC-e
    /// </summary>
    public static class IconHelper
    {
        // Caminhos dos ícones NFC-e
        public const string QrScannerIcon = "Icons/qr_scanner.svg";
        public const string InvoiceIcon = "Icons/invoice.svg";
        public const string ShoppingCartIcon = "Icons/shopping_cart.svg";
        public const string AnalyticsIcon = "Icons/analytics.svg";
        public const string MoneyIcon = "Icons/money.svg";
        public const string SettingsIcon = "Icons/settings.svg";
        public const string HistoryIcon = "Icons/history.svg";
        public const string CameraIcon = "Icons/camera.svg";
        
        // Imagens principais
        public const string HeroImage = "nfce_hero.svg";
        
        /// <summary>
        /// Cria um Image control com o ícone especificado
        /// </summary>
        public static Image CreateIcon(string iconPath, double size = 24)
        {
            return new Image
            {
                Source = iconPath,
                WidthRequest = size,
                HeightRequest = size,
                Aspect = Aspect.AspectFit
            };
        }
        
        /// <summary>
        /// Cria um ImageButton com o ícone especificado
        /// </summary>
        public static ImageButton CreateIconButton(string iconPath, double size = 32)
        {
            return new ImageButton
            {
                Source = iconPath,
                WidthRequest = size,
                HeightRequest = size,
                Aspect = Aspect.AspectFit,
                BackgroundColor = Microsoft.Maui.Graphics.Colors.Transparent
            };
        }
        
        /// <summary>
        /// Cores padrão do tema NFC-e
        /// </summary>
        public static class AppColors
        {
            public static readonly Color PrimaryBlue = Color.FromArgb("#1e40af");
            public static readonly Color SecondaryBlue = Color.FromArgb("#3b82f6");
            public static readonly Color SuccessGreen = Color.FromArgb("#10b981");
            public static readonly Color WarningYellow = Color.FromArgb("#f59e0b");
            public static readonly Color ErrorRed = Color.FromArgb("#ef4444");
            public static readonly Color NeutralGray = Color.FromArgb("#6b7280");
            public static readonly Color BackgroundLight = Color.FromArgb("#f8fafc");
            public static readonly Color BackgroundDark = Color.FromArgb("#0f172a");
        }
    }
}
