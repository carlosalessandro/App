using App.Services;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace App.ViewModels
{
    public class ConfigViewModel : BaseViewModel
    {
        private readonly ConfigService _configService;

        // NFCe API Settings
        private bool _apiEnabled;
        private string _nfceApiKey = string.Empty;
        private string _nfceApiUrl = string.Empty;
        private int _apiTimeout;
        private bool _cacheEnabled;
        private int _retryAttempts;

        // OpenAI Settings
        private string _openAiApiKey = string.Empty;
        private string _openAiEndpoint = string.Empty;
        private double _temperature;

        // Dashboard Settings
        private bool _autoRefresh;
        private int _maxNotas;
        private int _selectedChartType;

        // ML Settings
        private bool _enablePredictions;
        private int _minDataPoints;
        private int _maxCategories;

        public ConfigViewModel(ConfigService configService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            Title = "Configurações";

            SaveCommand = new AsyncRelayCommand(SaveConfigurationsAsync);
            TestApiConnectionCommand = new AsyncRelayCommand(TestApiConnectionAsync);

            LoadSettings();
        }

        #region Properties

        public bool ApiEnabled
        {
            get => _apiEnabled;
            set => SetProperty(ref _apiEnabled, value);
        }

        public string NfceApiKey
        {
            get => _nfceApiKey;
            set => SetProperty(ref _nfceApiKey, value);
        }

        public string NfceApiUrl
        {
            get => _nfceApiUrl;
            set => SetProperty(ref _nfceApiUrl, value);
        }

        public int ApiTimeout
        {
            get => _apiTimeout;
            set => SetProperty(ref _apiTimeout, value);
        }

        public bool CacheEnabled
        {
            get => _cacheEnabled;
            set => SetProperty(ref _cacheEnabled, value);
        }

        public int RetryAttempts
        {
            get => _retryAttempts;
            set => SetProperty(ref _retryAttempts, value);
        }

        public string OpenAiApiKey
        {
            get => _openAiApiKey;
            set => SetProperty(ref _openAiApiKey, value);
        }

        public string OpenAiEndpoint
        {
            get => _openAiEndpoint;
            set => SetProperty(ref _openAiEndpoint, value);
        }

        public double Temperature
        {
            get => _temperature;
            set => SetProperty(ref _temperature, value);
        }

        public bool AutoRefresh
        {
            get => _autoRefresh;
            set => SetProperty(ref _autoRefresh, value);
        }

        public int MaxNotas
        {
            get => _maxNotas;
            set => SetProperty(ref _maxNotas, value);
        }

        public int SelectedChartType
        {
            get => _selectedChartType;
            set => SetProperty(ref _selectedChartType, value);
        }

        public bool EnablePredictions
        {
            get => _enablePredictions;
            set => SetProperty(ref _enablePredictions, value);
        }

        public int MinDataPoints
        {
            get => _minDataPoints;
            set => SetProperty(ref _minDataPoints, value);
        }

        public int MaxCategories
        {
            get => _maxCategories;
            set => SetProperty(ref _maxCategories, value);
        }

        #endregion

        #region Commands

        public ICommand SaveCommand { get; }
        public ICommand TestApiConnectionCommand { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Obtém a página principal de forma segura
        /// </summary>
        private Page? GetMainPage()
        {
            try
            {
                return Application.Current?.Windows?.FirstOrDefault()?.Page;
            }
            catch
            {
                return null;
            }
        }

        private void LoadSettings()
        {
            // Carregar configurações da API NFC-e
            ApiEnabled = _configService.GetBoolPreference("NFCe", "ApiEnabled", true);
            NfceApiKey = _configService.GetFromPreferences("NFCe", "ApiKey", string.Empty);
            NfceApiUrl = _configService.GetFromPreferences("NFCe", "ApiUrl", string.Empty);
            ApiTimeout = _configService.GetIntPreference("NFCe", "TimeoutSeconds", 30);
            CacheEnabled = _configService.GetBoolPreference("NFCe", "EnableCache", true);
            RetryAttempts = _configService.GetIntPreference("NFCe", "RetryAttempts", 3);

            // Carregar configurações do OpenAI
            OpenAiApiKey = _configService.GetFromPreferences("OpenAI", "ApiKey", string.Empty);
            OpenAiEndpoint = _configService.GetFromPreferences("OpenAI", "Endpoint", string.Empty);
            Temperature = _configService.GetValue<double>("OpenAI", "Temperature", 0.7);

            // Carregar configurações do Dashboard
            AutoRefresh = _configService.GetBoolPreference("Dashboard", "EnableAutoRefresh", false);
            MaxNotas = _configService.GetIntPreference("Dashboard", "MaxNotasToAnalyze", 100);

            string chartType = _configService.GetValue<string>("Dashboard", "DefaultChartType", "bar");
            SelectedChartType = chartType == "bar" ? 0 : chartType == "pie" ? 1 : 2;

            // Carregar configurações de ML
            EnablePredictions = _configService.GetBoolPreference("ML", "EnablePredictions", true);
            MinDataPoints = _configService.GetIntPreference("ML", "MinimumDataPointsForAnalysis", 5);
            MaxCategories = _configService.GetIntPreference("ML", "MaxCategoriesInAnalysis", 5);
        }

        private async Task SaveConfigurationsAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                // Salvar configurações da API NFC-e
                _configService.SetBoolPreference("NFCe", "ApiEnabled", ApiEnabled);
                _configService.SaveToPreferences("NFCe", "ApiKey", NfceApiKey);
                _configService.SaveToPreferences("NFCe", "ApiUrl", NfceApiUrl);
                _configService.SetIntPreference("NFCe", "TimeoutSeconds", ApiTimeout);
                _configService.SetBoolPreference("NFCe", "EnableCache", CacheEnabled);
                _configService.SetIntPreference("NFCe", "RetryAttempts", RetryAttempts);

                // Salvar configurações do OpenAI
                _configService.SaveToPreferences("OpenAI", "ApiKey", OpenAiApiKey);
                _configService.SaveToPreferences("OpenAI", "Endpoint", OpenAiEndpoint);
                _configService.SaveToPreferences("OpenAI", "Temperature", Temperature.ToString("0.0"));

                // Salvar configurações do Dashboard
                _configService.SetBoolPreference("Dashboard", "EnableAutoRefresh", AutoRefresh);
                _configService.SetIntPreference("Dashboard", "MaxNotasToAnalyze", MaxNotas);

                string chartType = SelectedChartType == 0 ? "bar" : SelectedChartType == 1 ? "pie" : "line";
                _configService.SaveToPreferences("Dashboard", "DefaultChartType", chartType);

                // Salvar configurações de ML
                _configService.SetBoolPreference("ML", "EnablePredictions", EnablePredictions);
                _configService.SetIntPreference("ML", "MinimumDataPointsForAnalysis", MinDataPoints);
                _configService.SetIntPreference("ML", "MaxCategoriesInAnalysis", MaxCategories);

                var page = GetMainPage();
                if (page != null)
                {
                    await page.DisplayAlert("Sucesso", "✅ Configurações salvas com sucesso!", "OK");
                }
            });
        }

        private async Task TestApiConnectionAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                // Criar instância temporária do serviço para testar
                var apiService = new NFCeApiService(_configService);
                var conectado = await apiService.TestarConexaoAsync();

                var page = GetMainPage();
                if (page != null)
                {
                    if (conectado)
                    {
                        await page.DisplayAlert("Sucesso", "✅ Conexão com a API da SEFAZ estabelecida com sucesso!", "OK");
                    }
                    else
                    {
                        await page.DisplayAlert("Erro", "❌ Não foi possível conectar à API da SEFAZ.\n\nVerifique:\n• Conexão com a internet\n• URL da API\n• Firewall/Proxy", "OK");
                    }
                }
            });
        }

        #endregion
    }
}
