using App.Services;
using System;

namespace App.Views
{
    public partial class ConfigPage : ContentPage
    {
        private readonly ConfigService _configService;

        public ConfigPage(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            LoadSettings();

            // Configurar eventos para atualização dos labels
            TemperatureSlider.ValueChanged += (s, e) => TemperatureLabel.Text = e.NewValue.ToString("0.0");
            MaxNotasSlider.ValueChanged += (s, e) => MaxNotasLabel.Text = ((int)e.NewValue).ToString();
            MinDataPointsSlider.ValueChanged += (s, e) => MinDataPointsLabel.Text = ((int)e.NewValue).ToString();
            MaxCategoriesSlider.ValueChanged += (s, e) => MaxCategoriesLabel.Text = ((int)e.NewValue).ToString();
            ApiTimeoutSlider.ValueChanged += (s, e) => ApiTimeoutLabel.Text = ((int)e.NewValue).ToString();
            RetryAttemptsSlider.ValueChanged += (s, e) => RetryAttemptsLabel.Text = ((int)e.NewValue).ToString();
        }

        private void LoadSettings()
        {
            // Carregar configurações da API NFC-e
            ApiEnabledSwitch.IsToggled = _configService.GetBoolPreference("NFCe", "ApiEnabled", true);
            NfceApiKeyEntry.Text = _configService.GetFromPreferences("NFCe", "ApiKey", string.Empty);
            NfceApiUrlEntry.Text = _configService.GetFromPreferences("NFCe", "ApiUrl", string.Empty);
            ApiTimeoutSlider.Value = _configService.GetIntPreference("NFCe", "TimeoutSeconds", 30);
            CacheEnabledSwitch.IsToggled = _configService.GetBoolPreference("NFCe", "EnableCache", true);
            RetryAttemptsSlider.Value = _configService.GetIntPreference("NFCe", "RetryAttempts", 3);

            // Carregar configurações do OpenAI
            ApiKeyEntry.Text = _configService.GetFromPreferences("OpenAI", "ApiKey", string.Empty);
            EndpointEntry.Text = _configService.GetFromPreferences("OpenAI", "Endpoint", string.Empty);
            TemperatureSlider.Value = _configService.GetValue<double>("OpenAI", "Temperature", 0.7);

            // Carregar configurações do Dashboard
            AutoRefreshSwitch.IsToggled = _configService.GetBoolPreference("Dashboard", "EnableAutoRefresh", false);
            MaxNotasSlider.Value = _configService.GetIntPreference("Dashboard", "MaxNotasToAnalyze", 100);

            string chartType = _configService.GetValue<string>("Dashboard", "DefaultChartType", "bar");
            ChartTypePicker.SelectedIndex = chartType == "bar" ? 0 : chartType == "pie" ? 1 : 2;

            // Carregar configurações de ML
            EnablePredictionsSwitch.IsToggled = _configService.GetBoolPreference("ML", "EnablePredictions", true);
            MinDataPointsSlider.Value = _configService.GetIntPreference("ML", "MinimumDataPointsForAnalysis", 5);
            MaxCategoriesSlider.Value = _configService.GetIntPreference("ML", "MaxCategoriesInAnalysis", 5);
        }

        private async void OnSaveButtonClicked(object sender, EventArgs e)
        {
            try
            {
                // Salvar configurações da API NFC-e
                _configService.SetBoolPreference("NFCe", "ApiEnabled", ApiEnabledSwitch.IsToggled);
                _configService.SaveToPreferences("NFCe", "ApiKey", NfceApiKeyEntry.Text ?? string.Empty);
                _configService.SaveToPreferences("NFCe", "ApiUrl", NfceApiUrlEntry.Text ?? string.Empty);
                _configService.SetIntPreference("NFCe", "TimeoutSeconds", (int)ApiTimeoutSlider.Value);
                _configService.SetBoolPreference("NFCe", "EnableCache", CacheEnabledSwitch.IsToggled);
                _configService.SetIntPreference("NFCe", "RetryAttempts", (int)RetryAttemptsSlider.Value);

                // Salvar configurações do OpenAI
                _configService.SaveToPreferences("OpenAI", "ApiKey", ApiKeyEntry.Text ?? string.Empty);
                _configService.SaveToPreferences("OpenAI", "Endpoint", EndpointEntry.Text ?? string.Empty);
                _configService.SaveToPreferences("OpenAI", "Temperature", TemperatureSlider.Value.ToString("0.0"));

                // Salvar configurações do Dashboard
                _configService.SetBoolPreference("Dashboard", "EnableAutoRefresh", AutoRefreshSwitch.IsToggled);
                _configService.SetIntPreference("Dashboard", "MaxNotasToAnalyze", (int)MaxNotasSlider.Value);

                string chartType = ChartTypePicker.SelectedIndex == 0 ? "bar" : ChartTypePicker.SelectedIndex == 1 ? "pie" : "line";
                _configService.SaveToPreferences("Dashboard", "DefaultChartType", chartType);

                // Salvar configurações de ML
                _configService.SetBoolPreference("ML", "EnablePredictions", EnablePredictionsSwitch.IsToggled);
                _configService.SetIntPreference("ML", "MinimumDataPointsForAnalysis", (int)MinDataPointsSlider.Value);
                _configService.SetIntPreference("ML", "MaxCategoriesInAnalysis", (int)MaxCategoriesSlider.Value);

                await DisplayAlert("Sucesso", "✅ Configurações salvas com sucesso!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"❌ Erro ao salvar configurações: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"Erro ao salvar configurações: {ex}");
            }
        }

        private async void OnTestApiConnectionClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button != null)
                {
                    button.IsEnabled = false;
                    button.Text = "Testando...";
                }

                // Criar instância temporária do serviço para testar
                var apiService = new NFCeApiService(_configService);

                var conectado = await apiService.TestarConexaoAsync();

                if (conectado)
                {
                    await DisplayAlert("Sucesso", "✅ Conexão com a API da SEFAZ estabelecida com sucesso!", "OK");
                }
                else
                {
                    await DisplayAlert("Erro", "❌ Não foi possível conectar à API da SEFAZ.\n\nVerifique:\n• Conexão com a internet\n• URL da API\n• Firewall/Proxy", "OK");
                }

                if (button != null)
                {
                    button.IsEnabled = true;
                    button.Text = "Testar Conexão API";
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Erro", $"❌ Erro ao testar conexão: {ex.Message}", "OK");
                System.Diagnostics.Debug.WriteLine($"Erro ao testar API: {ex}");

                var button = sender as Button;
                if (button != null)
                {
                    button.IsEnabled = true;
                    button.Text = "Testar Conexão API";
                }
            }
        }
    }
}