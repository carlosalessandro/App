using App.Helpers;
using Microsoft.Maui.Controls;

namespace App.Examples
{
    /// <summary>
    /// Exemplo de como usar os novos ícones NFC-e no app
    /// </summary>
    public class IconUsageExample : ContentPage
    {
        public IconUsageExample()
        {
            Title = "Ícones NFC-e";
            BackgroundColor = IconHelper.AppColors.BackgroundLight;

            var scrollView = new ScrollView
            {
                Content = new StackLayout
                {
                    Padding = 20,
                    Spacing = 15,
                    Children =
                    {
                        // Título
                        new Label
                        {
                            Text = "🎨 Banco de Ícones NFC-e",
                            FontSize = 24,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = IconHelper.AppColors.PrimaryBlue,
                            HorizontalOptions = LayoutOptions.Center
                        },

                        // Seção de ícones individuais
                        CreateIconSection("Scanner QR Code", IconHelper.QrScannerIcon),
                        CreateIconSection("Nota Fiscal", IconHelper.InvoiceIcon),
                        CreateIconSection("Carrinho de Compras", IconHelper.ShoppingCartIcon),
                        CreateIconSection("Análises", IconHelper.AnalyticsIcon),
                        CreateIconSection("Valores", IconHelper.MoneyIcon),
                        CreateIconSection("Configurações", IconHelper.SettingsIcon),
                        CreateIconSection("Histórico", IconHelper.HistoryIcon),
                        CreateIconSection("Câmera", IconHelper.CameraIcon),

                        // Seção de botões
                        new Label
                        {
                            Text = "Botões com Ícones:",
                            FontSize = 18,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = IconHelper.AppColors.NeutralGray,
                            Margin = new Thickness(0, 20, 0, 10)
                        },

                        new Grid
                        {
                            ColumnDefinitions =
                            {
                                new ColumnDefinition { Width = GridLength.Star },
                                new ColumnDefinition { Width = GridLength.Star },
                                new ColumnDefinition { Width = GridLength.Star },
                                new ColumnDefinition { Width = GridLength.Star }
                            },
                            RowDefinitions =
                            {
                                new RowDefinition { Height = GridLength.Auto },
                                new RowDefinition { Height = GridLength.Auto }
                            },
                            Children =
                            {
                                CreateIconButton(IconHelper.QrScannerIcon, "Escanear", 0, 0),
                                CreateIconButton(IconHelper.InvoiceIcon, "Notas", 1, 0),
                                CreateIconButton(IconHelper.ShoppingCartIcon, "Compras", 2, 0),
                                CreateIconButton(IconHelper.AnalyticsIcon, "Relatórios", 3, 0),
                                CreateIconButton(IconHelper.MoneyIcon, "Valores", 0, 1),
                                CreateIconButton(IconHelper.SettingsIcon, "Config", 1, 1),
                                CreateIconButton(IconHelper.HistoryIcon, "Histórico", 2, 1),
                                CreateIconButton(IconHelper.CameraIcon, "Foto", 3, 1)
                            }
                        },

                        // Paleta de cores
                        new Label
                        {
                            Text = "Paleta de Cores:",
                            FontSize = 18,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = IconHelper.AppColors.NeutralGray,
                            Margin = new Thickness(0, 20, 0, 10)
                        },

                        CreateColorPalette()
                    }
                }
            };

            Content = scrollView;
        }

        private View CreateIconSection(string title, string iconPath)
        {
            return new Border
            {
                BackgroundColor = Colors.White,
                Stroke = new SolidColorBrush(IconHelper.AppColors.SecondaryBlue),
                StrokeThickness = 1,
                Padding = 15,
                Content = new StackLayout
                {
                    Orientation = StackOrientation.Horizontal,
                    Children =
                    {
                        IconHelper.CreateIcon(iconPath, 32),
                        new Label
                        {
                            Text = title,
                            FontSize = 16,
                            TextColor = IconHelper.AppColors.NeutralGray,
                            VerticalOptions = LayoutOptions.Center,
                            Margin = new Thickness(15, 0, 0, 0)
                        }
                    }
                }
            };
        }

        private View CreateIconButton(string iconPath, string text, int column, int row)
        {
            var button = new Button
            {
                Text = text,
                FontSize = 12,
                BackgroundColor = IconHelper.AppColors.PrimaryBlue,
                TextColor = Colors.White,
                CornerRadius = 8,
                Padding = new Thickness(5)
            };

            var stackLayout = new StackLayout
            {
                Children =
                {
                    IconHelper.CreateIcon(iconPath, 24),
                    button
                },
                Spacing = 5
            };

            Grid.SetColumn(stackLayout, column);
            Grid.SetRow(stackLayout, row);

            return stackLayout;
        }

        private View CreateColorPalette()
        {
            return new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                RowDefinitions =
                {
                    new RowDefinition { Height = 50 },
                    new RowDefinition { Height = 50 }
                },
                Children =
                {
                    CreateColorSwatch("Primary Blue", IconHelper.AppColors.PrimaryBlue, 0, 0),
                    CreateColorSwatch("Secondary Blue", IconHelper.AppColors.SecondaryBlue, 1, 0),
                    CreateColorSwatch("Success Green", IconHelper.AppColors.SuccessGreen, 2, 0),
                    CreateColorSwatch("Warning Yellow", IconHelper.AppColors.WarningYellow, 3, 0),
                    CreateColorSwatch("Error Red", IconHelper.AppColors.ErrorRed, 0, 1),
                    CreateColorSwatch("Neutral Gray", IconHelper.AppColors.NeutralGray, 1, 1),
                    CreateColorSwatch("Light BG", IconHelper.AppColors.BackgroundLight, 2, 1),
                    CreateColorSwatch("Dark BG", IconHelper.AppColors.BackgroundDark, 3, 1)
                }
            };
        }

        private View CreateColorSwatch(string name, Color color, int column, int row)
        {
            var frame = new Border
            {
                BackgroundColor = color,
                Stroke = new SolidColorBrush(Colors.Gray),
                StrokeThickness = 1,
                Padding = 5,
                Content = new Label
                {
                    Text = name,
                    FontSize = 10,
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            Grid.SetColumn(frame, column);
            Grid.SetRow(frame, row);

            return frame;
        }
    }
}
