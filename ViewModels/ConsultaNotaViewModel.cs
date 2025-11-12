using App.Models;
using App.Services;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
 

namespace App.ViewModels
{
    /// <summary>
    /// ViewModel para consulta de notas fiscais de forma genérica e prática
    /// Implementa MVVM com binding para interface
    /// </summary>
    public class ConsultaNotaViewModel : BaseViewModel
    {
        private readonly ISeleniumNFCeService _seleniumService;
        private readonly INFCeRepository _repository;
        private string _urlConsulta = string.Empty;
        private NFCe? _notaAtual;
        private bool _isConsultando;
        private string _statusConsulta = "Pronto para consultar";

        public ConsultaNotaViewModel()
        {
            Title = "Consulta de Notas Fiscais";
            
            // Inicializar serviços
            _seleniumService = new SeleniumNFCeService();
            _repository = DependencyService.Get<INFCeRepository>();
            
            // Inicializar coleções
            HistoricoNotas = new ObservableCollection<NFCe>();
            ItensNota = new ObservableCollection<NFCeItem>();
            
            // Inicializar comandos
            ConsultarCommand = new AsyncRelayCommand(ConsultarNotaAsync, () => CanConsultar);
            LimparCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(LimparDados);
            SalvarCommand = new AsyncRelayCommand(SalvarNotaAsync, () => CanSalvar);
            CarregarHistoricoCommand = new AsyncRelayCommand(CarregarHistoricoAsync);
            SelecionarNotaCommand = new RelayCommand<NFCe>(SelecionarNota);
            
            // URL de exemplo para facilitar testes
            UrlConsulta = "https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC";
            
            // Carregar histórico inicial
            _ = Task.Run(CarregarHistoricoAsync);
        }

        #region Propriedades Bindáveis

        /// <summary>
        /// URL da nota fiscal para consulta
        /// </summary>
        public string UrlConsulta
        {
            get => _urlConsulta;
            set
            {
                if (SetProperty(ref _urlConsulta, value))
                {
                    OnPropertyChanged(nameof(CanConsultar));
                    ((AsyncRelayCommand)ConsultarCommand).NotifyCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Nota fiscal atual sendo exibida
        /// </summary>
        public NFCe? NotaAtual
        {
            get => _notaAtual;
            set
            {
                if (SetProperty(ref _notaAtual, value))
                {
                    AtualizarItensNota();
                    OnPropertyChanged(nameof(CanSalvar));
                    OnPropertyChanged(nameof(HasNota));
                    OnPropertyChanged(nameof(ResumoNota));
                    // Correção: AsyncRelayCommand usa NotifyCanExecuteChanged()
                    (SalvarCommand as AsyncRelayCommand)?.NotifyCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Indica se está consultando uma nota
        /// </summary>
        public bool IsConsultando
        {
            get => _isConsultando;
            set => SetProperty(ref _isConsultando, value);
        }

        /// <summary>
        /// Status atual da consulta
        /// </summary>
        public string StatusConsulta
        {
            get => _statusConsulta;
            set => SetProperty(ref _statusConsulta, value);
        }

        /// <summary>
        /// Histórico de notas consultadas
        /// </summary>
        public ObservableCollection<NFCe> HistoricoNotas { get; }

        /// <summary>
        /// Itens da nota atual
        /// </summary>
        public ObservableCollection<NFCeItem> ItensNota { get; }

        /// <summary>
        /// Indica se há uma nota carregada
        /// </summary>
        public bool HasNota => NotaAtual != null;

        /// <summary>
        /// Resumo da nota atual
        /// </summary>
        public string ResumoNota => NotaAtual != null 
            ? $"{NotaAtual.NomeEmitente} - {NotaAtual.DataEmissao:dd/MM/yyyy} - R$ {NotaAtual.ValorTotal:F2}"
            : "Nenhuma nota carregada";

        /// <summary>
        /// Pode consultar nota
        /// </summary>
        public bool CanConsultar => !string.IsNullOrWhiteSpace(UrlConsulta) && !IsConsultando;

        /// <summary>
        /// Pode salvar nota
        /// </summary>
        public bool CanSalvar => NotaAtual != null && !IsConsultando;

        #endregion

        #region Comandos

        public ICommand ConsultarCommand { get; }
        public ICommand LimparCommand { get; }
        public ICommand SalvarCommand { get; }
        public ICommand CarregarHistoricoCommand { get; }
        public ICommand SelecionarNotaCommand { get; }

        #endregion

        #region Métodos Públicos

        /// <summary>
        /// Consulta uma nota fiscal pela URL
        /// </summary>
        public async Task ConsultarNotaAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                IsConsultando = true;
                StatusConsulta = "Iniciando consulta...";

                Debug.WriteLine($"[ConsultaNotaViewModel] Consultando URL: {UrlConsulta}");

                // Validar URL
                if (!IsUrlValida(UrlConsulta))
                {
                    throw new ArgumentException("URL inválida. Verifique se é uma URL do portal SC.");
                }

                StatusConsulta = "Carregando página...";
                
                // Usar Selenium para extrair dados
                var nota = await _seleniumService.ExtractNFCeFromPortalAsync(UrlConsulta);

                if (nota == null)
                {
                    throw new InvalidOperationException("Não foi possível extrair dados da nota fiscal. Verifique se a URL está correta.");
                }

                StatusConsulta = "Processando dados...";

                // Validar dados extraídos
                if (string.IsNullOrEmpty(nota.NomeEmitente))
                {
                    throw new InvalidOperationException("Dados da nota incompletos. Tente novamente.");
                }

                NotaAtual = nota;
                StatusConsulta = $"Consulta concluída - {nota.Itens?.Count ?? 0} itens encontrados";

                Debug.WriteLine($"[ConsultaNotaViewModel] ✅ Nota extraída: {nota.NomeEmitente} - {nota.Itens?.Count ?? 0} itens");
            });

            IsConsultando = false;
        }

        /// <summary>
        /// Limpa os dados atuais
        /// </summary>
        public void LimparDados()
        {
            NotaAtual = null;
            ItensNota.Clear();
            StatusConsulta = "Dados limpos";
            ClearError();
        }

        /// <summary>
        /// Salva a nota atual no repositório
        /// </summary>
        public async Task SalvarNotaAsync()
        {
            if (NotaAtual == null) return;

            await ExecuteSafeAsync(async () =>
            {
                StatusConsulta = "Salvando nota...";

                // Verificar se já existe
                var existente = await _repository.GetByChaveAcessoAsync(NotaAtual.ChaveAcesso ?? "");
                
                if (existente != null)
                {
                    StatusConsulta = "Atualizando nota existente...";
                    await _repository.UpdateAsync(NotaAtual);
                }
                else
                {
                    StatusConsulta = "Salvando nova nota...";
                    await _repository.AddAsync(NotaAtual);
                }

                StatusConsulta = "Nota salva com sucesso!";
                
                // Recarregar histórico
                await CarregarHistoricoAsync();

                Debug.WriteLine($"[ConsultaNotaViewModel] ✅ Nota salva: {NotaAtual.Id}");
            });
        }

        /// <summary>
        /// Carrega o histórico de notas
        /// </summary>
        public async Task CarregarHistoricoAsync()
        {
            await ExecuteSafeAsync(async () =>
            {
                StatusConsulta = "Carregando histórico...";

                var notas = await _repository.GetAllAsync();
                
                HistoricoNotas.Clear();
                foreach (var nota in notas.Take(20)) // Limitar a 20 mais recentes
                {
                    HistoricoNotas.Add(nota);
                }

                StatusConsulta = $"Histórico carregado - {HistoricoNotas.Count} notas";

                Debug.WriteLine($"[ConsultaNotaViewModel] ✅ Histórico carregado: {HistoricoNotas.Count} notas");
            });
        }

        /// <summary>
        /// Seleciona uma nota do histórico
        /// </summary>
        public void SelecionarNota(NFCe? nota)
        {
            if (nota != null)
            {
                NotaAtual = nota;
                StatusConsulta = $"Nota selecionada: {nota.NomeEmitente}";
                
                Debug.WriteLine($"[ConsultaNotaViewModel] Nota selecionada: {nota.Id}");
            }
        }

        /// <summary>
        /// Define uma URL de consulta
        /// </summary>
        public void SetUrl(string url)
        {
            UrlConsulta = url;
            StatusConsulta = "URL definida - pronto para consultar";
        }

        /// <summary>
        /// Consulta rápida com URL
        /// </summary>
        public async Task ConsultaRapidaAsync(string url)
        {
            SetUrl(url);
            await ConsultarNotaAsync();
        }

        #endregion

        #region Métodos Privados

        private void AtualizarItensNota()
        {
            ItensNota.Clear();
            
            if (NotaAtual?.Itens != null)
            {
                foreach (var item in NotaAtual.Itens)
                {
                    ItensNota.Add(item);
                }
            }
        }

        private bool IsUrlValida(string url)
        {
            try
            {
                var uri = new Uri(url);
                return uri.Host.Contains("sat.sef.sc.gov.br") && 
                       uri.AbsolutePath.Contains("/nfce/consulta") &&
                       uri.Query.Contains("p=");
            }
            catch
            {
                return false;
            }
        }

        protected override async Task OnErrorOccurred(Exception exception)
        {
            await base.OnErrorOccurred(exception);
            StatusConsulta = $"Erro: {exception.Message}";
            IsConsultando = false;
        }

        #endregion

        #region Métodos Utilitários

        /// <summary>
        /// Gera estatísticas do histórico
        /// </summary>
        public (int TotalNotas, decimal ValorTotal, string UltimaConsulta) GetEstatisticas()
        {
            var totalNotas = HistoricoNotas.Count;
            var valorTotal = HistoricoNotas.Sum(n => n.ValorTotal);
            var ultimaConsulta = HistoricoNotas.Any() 
                ? HistoricoNotas.Max(n => n.DataEmissao).ToString("dd/MM/yyyy HH:mm")
                : "Nenhuma consulta";

            return (totalNotas, valorTotal, ultimaConsulta);
        }

        /// <summary>
        /// Exporta dados da nota atual
        /// </summary>
        public string ExportarNotaAtual()
        {
            if (NotaAtual == null) return string.Empty;

            var dados = $"NOTA FISCAL ELETRÔNICA\n";
            dados += $"Emitente: {NotaAtual.NomeEmitente}\n";
            dados += $"Data: {NotaAtual.DataEmissao:dd/MM/yyyy HH:mm}\n";
            dados += $"Valor Total: R$ {NotaAtual.ValorTotal:F2}\n";
            dados += $"Chave: {NotaAtual.ChaveAcesso}\n\n";
            dados += $"ITENS ({NotaAtual.Itens?.Count ?? 0}):\n";

            if (NotaAtual.Itens != null)
            {
                foreach (var item in NotaAtual.Itens)
                {
                    dados += $"• {item.Descricao}\n";
                    dados += $"  Qtd: {item.Quantidade:F3} {item.UnidadeMedida} x R$ {item.ValorUnitario:F2} = R$ {item.ValorTotal:F2}\n";
                }
            }

            return dados;
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            try
            {
                //_seleniumService?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ConsultaNotaViewModel] Erro ao fazer dispose: {ex.Message}");
            }
        }

        #endregion
    }
}
