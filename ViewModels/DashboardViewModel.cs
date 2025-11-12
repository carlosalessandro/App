using App.Services;
using App.Models;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace App.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private readonly NFCeService _nfceService;
        private readonly IMLService _mlService;
        private readonly IChatGPTService _chatGPTService;

        private string _statusMessage = string.Empty;
        private int _totalNotas;
        private decimal _totalGasto;
        private decimal _mediaGasto;
        private string _analiseML = string.Empty;
        private string _perguntaAtual = string.Empty;

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public int TotalNotas
        {
            get => _totalNotas;
            set => SetProperty(ref _totalNotas, value);
        }

        public decimal TotalGasto
        {
            get => _totalGasto;
            set => SetProperty(ref _totalGasto, value);
        }

        public decimal MediaGasto
        {
            get => _mediaGasto;
            set => SetProperty(ref _mediaGasto, value);
        }

        public string AnaliseML
        {
            get => _analiseML;
            set => SetProperty(ref _analiseML, value);
        }

        public string PerguntaAtual
        {
            get => _perguntaAtual;
            set
            {
                if (SetProperty(ref _perguntaAtual, value))
                {
                    ((Command)EnviarPerguntaCommand).ChangeCanExecute();
                }
            }
        }

        public ObservableCollection<MensagemViewModel> Mensagens { get; set; }

        public ICommand GerarAnaliseCommand { get; }
        public ICommand EnviarPerguntaCommand { get; }
        public ICommand CarregarDadosCommand { get; }

        public DashboardViewModel(NFCeService nfceService, IMLService mlService, IChatGPTService chatGPTService)
        {
            _nfceService = nfceService ?? throw new ArgumentNullException(nameof(nfceService));
            _mlService = mlService ?? throw new ArgumentNullException(nameof(mlService));
            _chatGPTService = chatGPTService ?? throw new ArgumentNullException(nameof(chatGPTService));

            Mensagens = new ObservableCollection<MensagemViewModel>();

            GerarAnaliseCommand = new Command(
                async () => await ExecuteGerarAnaliseCommand(),
                () => !IsBusy);

            EnviarPerguntaCommand = new Command(
                async () => await ExecuteEnviarPerguntaCommand(),
                () => !IsBusy && !string.IsNullOrWhiteSpace(PerguntaAtual));

            CarregarDadosCommand = new Command(
                async () => await CarregarDadosAsync());

            // Carregar dados iniciais
            _ = CarregarDadosAsync();
        }

        public async Task CarregarDadosAsync()
        {
            IsBusy = true;
            StatusMessage = "Carregando dados...";

            try
            {
                var notas = await _nfceService.GetAllNFCesAsync();

                if (notas != null && notas.Count > 0)
                {
                    TotalNotas = notas.Count;
                    TotalGasto = notas.Sum(n => n.ValorTotal);
                    MediaGasto = TotalGasto / TotalNotas;
                    StatusMessage = $"Dados carregados: {TotalNotas} notas fiscais";
                }
                else
                {
                    TotalNotas = 0;
                    TotalGasto = 0;
                    MediaGasto = 0;
                    StatusMessage = "Nenhuma nota fiscal encontrada. Escaneie QR Codes para começar.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Erro ao carregar dados: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar dashboard: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ExecuteGerarAnaliseCommand()
        {
            if (TotalNotas == 0)
            {
                AnaliseML = "Não há dados suficientes para análise. Escaneie algumas notas fiscais primeiro.";
                return;
            }

            IsBusy = true;
            StatusMessage = "Gerando análise com Machine Learning...";

            try
            {
                var notas = await _nfceService.GetAllNFCesAsync();
                var analise = await _mlService.AnalisarGastosAsync(notas);
                AnaliseML = analise;
                StatusMessage = "Análise gerada com sucesso!";
            }
            catch (Exception ex)
            {
                AnaliseML = $"Erro ao gerar análise: {ex.Message}";
                StatusMessage = "Erro ao gerar análise";
                System.Diagnostics.Debug.WriteLine($"Erro ao gerar análise ML: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ExecuteEnviarPerguntaCommand()
        {
            if (string.IsNullOrWhiteSpace(PerguntaAtual))
            {
                return;
            }

            IsBusy = true;
            var pergunta = PerguntaAtual;
            PerguntaAtual = string.Empty;

            // Adicionar pergunta do usuário
            Mensagens.Add(new MensagemViewModel
            {
                Texto = pergunta,
                IsUser = true
            });

            try
            {
                var resposta = await _chatGPTService.ObterRespostaAsync(pergunta);

                // Adicionar resposta do assistente
                Mensagens.Add(new MensagemViewModel
                {
                    Texto = resposta,
                    IsUser = false
                });

                StatusMessage = "Resposta recebida";
            }
            catch (Exception ex)
            {
                Mensagens.Add(new MensagemViewModel
                {
                    Texto = $"Erro ao obter resposta: {ex.Message}",
                    IsUser = false
                });
                StatusMessage = "Erro ao comunicar com ChatGPT";
                System.Diagnostics.Debug.WriteLine($"Erro ao enviar pergunta: {ex}");
            }
            finally
            {
                IsBusy = false;
            }
        }

    }

    public class MensagemViewModel
    {
        public string Texto { get; set; } = string.Empty;
        public bool IsUser { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}