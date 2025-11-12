using App.Models;
using App.Services;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using System.Diagnostics;
using System.Text.Json;

namespace App.ViewModels
{
    [QueryProperty(nameof(NFCeId), "NFCeId")]
    public class ItemListWebViewViewModel : INotifyPropertyChanged
    {
        private readonly NFCeService _nfceService;
        private readonly INFCeApiService _apiService;
        private string _nfceId = string.Empty;
        private NFCe? _currentNFCe;
        private bool _isBusy;
        private string _statusMessage = string.Empty;
        private ObservableCollection<NFCeItem> _extractedItems = new ObservableCollection<NFCeItem>();
        private string _webViewUrl = string.Empty;
        private bool _showWebView = true;
        private bool _showItemsList = false;
        private bool _showWebViewControls = false;
        private bool _hasExtractedItems = false;
        private DateTime? _lastExtractionTime;

        public string NFCeId
        {
            get => _nfceId;
            set
            {
                if (_nfceId != value)
                {
                    _nfceId = value;
                    OnPropertyChanged();
                    _ = LoadNFCeAsync();
                }
            }
        }

        public NFCe? CurrentNFCe
        {
            get => _currentNFCe;
            set
            {
                if (_currentNFCe != value)
                {
                    _currentNFCe = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<NFCeItem> ExtractedItems
        {
            get => _extractedItems;
            set
            {
                if (_extractedItems != value)
                {
                    _extractedItems = value;
                    OnPropertyChanged();
                    HasExtractedItems = value.Count > 0;
                }
            }
        }

        public string WebViewUrl
        {
            get => _webViewUrl;
            set
            {
                if (_webViewUrl != value)
                {
                    _webViewUrl = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged();
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool ShowWebView
        {
            get => _showWebView;
            set
            {
                if (_showWebView != value)
                {
                    _showWebView = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool ShowItemsList
        {
            get => _showItemsList;
            set
            {
                if (_showItemsList != value)
                {
                    _showItemsList = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool ShowWebViewControls
        {
            get => _showWebViewControls;
            set
            {
                if (_showWebViewControls != value)
                {
                    _showWebViewControls = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool HasExtractedItems
        {
            get => _hasExtractedItems;
            set
            {
                if (_hasExtractedItems != value)
                {
                    _hasExtractedItems = value;
                    OnPropertyChanged();
                }
            }
        }

        public DateTime? LastExtractionTime
        {
            get => _lastExtractionTime;
            set
            {
                if (_lastExtractionTime != value)
                {
                    _lastExtractionTime = value;
                    OnPropertyChanged();
                }
            }
        }

        public ICommand ReloadWebViewCommand { get; }
        public ICommand ExtractItemsCommand { get; }
        public ICommand SaveItemsCommand { get; }

        public ItemListWebViewViewModel(NFCeService nfceService, INFCeApiService apiService)
        {
            _nfceService = nfceService ?? throw new ArgumentNullException(nameof(nfceService));
            _apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));

            ExtractedItems = new ObservableCollection<NFCeItem>();

            ReloadWebViewCommand = new Command(async () => await ReloadWebView());
            ExtractItemsCommand = new Command(async () => await ExtractItemsFromWebView());
            SaveItemsCommand = new Command(async () => await SaveExtractedItems());
        }

        private async Task LoadNFCeAsync()
        {
            Debug.WriteLine($"[ItemListWebViewViewModel] ===== INICIANDO LoadNFCeAsync =====");
            Debug.WriteLine($"[ItemListWebViewViewModel] NFCeId recebido: {NFCeId}");

            if (string.IsNullOrEmpty(NFCeId))
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] ERRO: NFCeId está vazio!");
                StatusMessage = "❌ Erro: ID da nota não foi informado";
                return;
            }

            IsBusy = true;
            StatusMessage = "🔄 Carregando dados da NFC-e...";

            try
            {
                // Primeiro, tentar carregar do banco de dados
                CurrentNFCe = await _nfceService.GetNFCeWithItemsAsync(NFCeId);

                if (CurrentNFCe != null)
                {
                    Debug.WriteLine($"[ItemListWebViewViewModel] NFC-e encontrada no banco!");
                    Debug.WriteLine($"[ItemListWebViewViewModel]   Emitente: {CurrentNFCe.NomeEmitente}");
                    Debug.WriteLine($"[ItemListWebViewViewModel]   Valor: R$ {CurrentNFCe.ValorTotal:F2}");

                    // Verificar se já tem itens no banco
                    if (CurrentNFCe.Itens != null && CurrentNFCe.Itens.Any())
                    {
                        Debug.WriteLine($"[ItemListWebViewViewModel] {CurrentNFCe.Itens.Count} itens encontrados no banco");

                        ExtractedItems.Clear();
                        foreach (var item in CurrentNFCe.Itens)
                        {
                            ExtractedItems.Add(item);
                        }

                        ShowItemsList = true;
                        ShowWebView = false;
                        StatusMessage = $"✅ {ExtractedItems.Count} itens carregados do banco de dados";
                    }
                    else
                    {
                        Debug.WriteLine($"[ItemListWebViewViewModel] Nenhum item no banco, preparando WebView...");
                        await PrepareWebView();
                    }
                }
                else
                {
                    Debug.WriteLine($"[ItemListWebViewViewModel] NFC-e não encontrada no banco!");
                    StatusMessage = "❌ NFC-e não encontrada. Verifique se o QR Code foi processado corretamente.";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Erro: {ex.Message}");
                StatusMessage = $"❌ Erro ao carregar dados: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PrepareWebView()
        {
            try
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Preparando WebView...");

                // Extrair chave de acesso ou construir URL da SEFAZ
                var chaveAcesso = NFCeId;

                if (!string.IsNullOrEmpty(chaveAcesso) && chaveAcesso.Length >= 44)
                {
                    // Identificar UF e construir URL
                    var uf = chaveAcesso.Length >= 6 ? chaveAcesso.Substring(0, 2) : "35"; // Default SP

                    var urls = new Dictionary<string, string>
                    {
                        ["11"] = "https://www.sefaz.ro.gov.br/nfce/consulta",
                        ["12"] = "https://www.sefaz.ac.gov.br/nfce/consulta",
                        ["13"] = "https://www.sefaz.am.gov.br/nfce/consulta",
                        ["14"] = "https://www.sefaz.rr.gov.br/nfce/consulta",
                        ["15"] = "https://www.sefaz.pa.gov.br/nfce/consulta",
                        ["16"] = "https://www.sefaz.ap.gov.br/nfce/consulta",
                        ["17"] = "https://www.sefaz.to.gov.br/nfce/consulta",
                        ["21"] = "https://www.sefaz.ma.gov.br/nfce/consulta",
                        ["22"] = "https://www.sefaz.pi.gov.br/nfce/consulta",
                        ["23"] = "https://www.sefaz.ce.gov.br/nfce/consulta",
                        ["24"] = "https://www.sefaz.rn.gov.br/nfce/consulta",
                        ["25"] = "https://www.sefaz.pb.gov.br/nfce/consulta",
                        ["26"] = "https://www.sefaz.pe.gov.br/nfce/consulta",
                        ["27"] = "https://www.sefaz.al.gov.br/nfce/consulta",
                        ["28"] = "https://www.sefaz.se.gov.br/nfce/consulta",
                        ["29"] = "https://www.sefaz.ba.gov.br/nfce/consulta",
                        ["31"] = "https://www.sefaz.mg.gov.br/nfce/consulta",
                        ["32"] = "https://www.sefaz.es.gov.br/nfce/consulta",
                        ["33"] = "https://www.sefaz.rj.gov.br/nfce/consulta",
                        ["35"] = "https://www.fazenda.sp.gov.br/nfce/consulta",
                        ["41"] = "https://www.sefaz.pr.gov.br/nfce/consulta",
                        ["42"] = "https://sat.sef.sc.gov.br/nfce/consulta",
                        ["43"] = "https://www.sefaz.rs.gov.br/nfce/consulta",
                        ["50"] = "https://www.sefaz.ms.gov.br/nfce/consulta",
                        ["51"] = "https://www.sefaz.mt.gov.br/nfce/consulta",
                        ["52"] = "https://www.sefaz.go.gov.br/nfce/consulta",
                        ["53"] = "https://www.sefaz.df.gov.br/nfce/consulta"
                    };

                    if (urls.TryGetValue(uf, out var baseUrl))
                    {
                        WebViewUrl = $"{baseUrl}?chNFe={chaveAcesso}";
                    }
                    else
                    {
                        WebViewUrl = $"https://www.fazenda.sp.gov.br/nfce/consulta?chNFe={chaveAcesso}";
                    }

                    Debug.WriteLine($"[ItemListWebViewViewModel] URL da SEFAZ: {WebViewUrl}");

                    ShowWebView = true;
                    ShowItemsList = false;
                    ShowWebViewControls = true;
                    StatusMessage = "🌐 Carregue a página da NFC-e no WebView e extraia os itens";
                }
                else
                {
                    StatusMessage = "❌ Chave de acesso inválida para consulta na SEFAZ";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Erro ao preparar WebView: {ex.Message}");
                StatusMessage = $"❌ Erro ao preparar WebView: {ex.Message}";
            }
        }

        public void OnWebViewNavigating(string url)
        {
            Debug.WriteLine($"[ItemListWebViewViewModel] WebView navegando: {url}");
            StatusMessage = "🔄 Carregando página da SEFAZ...";
        }

        public async Task OnWebViewNavigated(WebView webView)
        {
            Debug.WriteLine($"[ItemListWebViewViewModel] WebView navegação concluída");
            StatusMessage = "✅ Página carregada. Use 'Extrair Itens' para capturar os dados.";

            // Tentar extração automática após um delay
            await Task.Delay(1000);
            await ExtractItemsFromWebView(webView);
        }

        public void OnWebViewNavigationFailed(string error)
        {
            Debug.WriteLine($"[ItemListWebViewViewModel] Erro na navegação: {error}");
            StatusMessage = $"❌ Erro ao carregar página: {error}";
        }

        private async Task ReloadWebView()
        {
            StatusMessage = "🔄 Recarregando página...";
            ExtractedItems.Clear();
            HasExtractedItems = false;
            await PrepareWebView();
        }

        private async Task ExtractItemsFromWebView(WebView webView = null)
        {
            Debug.WriteLine($"[ItemListWebViewViewModel] Iniciando extração de itens via JavaScript...");

            if (webView == null)
            {
                StatusMessage = "❌ WebView não disponível para extração";
                return;
            }

            IsBusy = true;
            StatusMessage = "🔍 Extraindo itens da página...";

            try
            {
                // JavaScript para extrair itens da página da SEFAZ
                var extractScript = @"
                (function() {
                    var items = [];
                    var tables = document.querySelectorAll('table');

                    // Procurar por diferentes padrões de tabelas de produtos
                    for (var i = 0; i < tables.length; i++) {
                        var table = tables[i];
                        var rows = table.querySelectorAll('tr');

                        for (var j = 0; j < rows.length; j++) {
                            var row = rows[j];
                            var cells = row.querySelectorAll('td');

                            if (cells.length >= 3) {
                                var item = {};
                                var hasProductInfo = false;

                                // Tentar extrair dados das células
                                for (var k = 0; k < cells.length; k++) {
                                    var cellText = cells[k].innerText || cells[k].textContent || '';
                                    cellText = cellText.trim();

                                    // Verificar se é descrição de produto (texto longo sem números no início)
                                    if (cellText.length > 10 && !cellText.match(/^[\d\s\.,]+$/) && !item.descricao) {
                                        item.descricao = cellText;
                                        hasProductInfo = true;
                                    }

                                    // Verificar se é quantidade (número pequeno, geralmente < 1000)
                                    var qtyMatch = cellText.match(/^(\d{1,3}(?:[,\.]\d{1,3})?)$/);
                                    if (qtyMatch && parseFloat(qtyMatch[1].replace(',', '.')) < 1000) {
                                        item.quantidade = parseFloat(qtyMatch[1].replace(',', '.'));
                                    }

                                    // Verificar se é valor monetário
                                    var valueMatch = cellText.match(/R?\$?\s*(\d{1,10}[,\.]\d{2})/);
                                    if (valueMatch) {
                                        var value = parseFloat(valueMatch[1].replace(',', '.'));
                                        if (value > 0) {
                                            if (!item.valorTotal || value > item.valorTotal) {
                                                item.valorTotal = value;
                                            }
                                            if (!item.valorUnitario || value < item.valorTotal) {
                                                item.valorUnitario = value;
                                            }
                                        }
                                    }

                                    // Verificar se é código do produto
                                    if (cellText.match(/^\d{1,20}$/) && !item.codigo) {
                                        item.codigo = cellText;
                                    }
                                }

                                // Adicionar item se tiver informações mínimas
                                if (hasProductInfo && item.descricao) {
                                    if (!item.quantidade) item.quantidade = 1;
                                    if (!item.valorTotal) item.valorTotal = 0;
                                    if (!item.valorUnitario) item.valorUnitario = item.valorTotal / item.quantidade;
                                    if (!item.codigo) item.codigo = (items.length + 1).toString().padStart(3, '0');

                                    items.push(item);
                                }
                            }
                        }
                    }

                    // Se não encontrou itens nas tabelas, tentar outras abordagens
                    if (items.length === 0) {
                        // Procurar por divs com classe de produto
                        var productDivs = document.querySelectorAll('div[class*=""produto""], div[class*=""item""], div[class*=""mercadoria""]');

                        for (var i = 0; i < productDivs.length; i++) {
                            var div = productDivs[i];
                            var text = div.innerText || div.textContent || '';

                            var item = {
                                codigo: (items.length + 1).toString().padStart(3, '0'),
                                descricao: text.substring(0, 100),
                                quantidade: 1,
                                unidadeMedida: 'UN',
                                valorUnitario: 0,
                                valorTotal: 0,
                                categoria: 'Extraído WebView'
                            };

                            // Tentar extrair valores do texto
                            var valueMatch = text.match(/R?\$?\s*(\d{1,10}[,\.]\d{2})/);
                            if (valueMatch) {
                                item.valorTotal = parseFloat(valueMatch[1].replace(',', '.'));
                                item.valorUnitario = item.valorTotal;
                            }

                            items.push(item);
                        }
                    }

                    return JSON.stringify(items);
                })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(extractScript);
                Debug.WriteLine($"[ItemListWebViewViewModel] Resultado da extração: {result}");

                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    try
                    {
                        // Parse do JSON retornado
                        var extractedData = JsonSerializer.Deserialize<dynamic[]>(result);

                        ExtractedItems.Clear();

                        if (extractedData != null && extractedData.Length > 0)
                        {
                            foreach (var itemData in extractedData)
                            {
                                var itemJson = JsonSerializer.Serialize(itemData);
                                var itemDict = JsonSerializer.Deserialize<Dictionary<string, object>>(itemJson);

                                var item = new NFCeItem
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    NFCeId = NFCeId,
                                    Codigo = itemDict.TryGetValue("codigo", out object codigo) ? codigo?.ToString() ?? "001" : "001",
                                    Descricao = itemDict.TryGetValue("descricao", out object desc) ? desc?.ToString() ?? "Produto extraído" : "Produto extraído",
                                    Quantidade = itemDict.TryGetValue("quantidade", out object qty) ? Convert.ToDecimal(qty) : 1m,
                                    UnidadeMedida = itemDict.TryGetValue("unidadeMedida", out object un) ? un?.ToString() ?? "UN" : "UN",
                                    ValorUnitario = itemDict.TryGetValue("valorUnitario", out object vUnit) ? Convert.ToDecimal(vUnit) : 0m,
                                    ValorTotal = itemDict.TryGetValue("valorTotal", out object vTotal) ? Convert.ToDecimal(vTotal) : 0m,
                                    Categoria = "Extraído WebView"
                                };

                                ExtractedItems.Add(item);
                                Debug.WriteLine($"[ItemListWebViewViewModel] Item extraído: {item.Descricao} - R$ {item.ValorTotal:F2}");
                            }

                            LastExtractionTime = DateTime.Now;
                            ShowItemsList = true;
                            StatusMessage = $"✅ {ExtractedItems.Count} itens extraídos com sucesso!";
                        }
                        else
                        {
                            StatusMessage = "⚠️ Nenhum item encontrado na página. Verifique se a NFC-e foi carregada corretamente.";
                        }
                    }
                    catch (JsonException ex)
                    {
                        Debug.WriteLine($"[ItemListWebViewViewModel] Erro ao parsear JSON: {ex.Message}");
                        StatusMessage = "❌ Erro ao processar dados extraídos";
                    }
                }
                else
                {
                    StatusMessage = "⚠️ Não foi possível extrair itens da página atual";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Erro na extração: {ex.Message}");
                StatusMessage = $"❌ Erro na extração: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SaveExtractedItems()
        {
            if (ExtractedItems.Count == 0)
            {
                StatusMessage = "⚠️ Nenhum item para salvar";
                return;
            }

            IsBusy = true;
            StatusMessage = "💾 Salvando itens no banco de dados...";

            try
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Salvando {ExtractedItems.Count} itens...");

                // Atualizar a NFC-e atual com os itens extraídos
                if (CurrentNFCe != null)
                {
                    CurrentNFCe.Itens = ExtractedItems.ToList();

                    // Usar o método de reprocessamento para salvar os novos itens
                    var updatedNFCe = await _nfceService.ReprocessarNFCeAsync(NFCeId);

                    if (updatedNFCe != null)
                    {
                        CurrentNFCe = updatedNFCe;
                        StatusMessage = $"✅ {ExtractedItems.Count} itens salvos com sucesso!";

                        // Mostrar lista final
                        ShowWebView = false;
                        ShowItemsList = true;
                        ShowWebViewControls = false;
                    }
                    else
                    {
                        StatusMessage = "❌ Erro ao salvar itens no banco de dados";
                    }
                }
                else
                {
                    StatusMessage = "❌ NFC-e não está carregada";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ItemListWebViewViewModel] Erro ao salvar: {ex.Message}");
                StatusMessage = $"❌ Erro ao salvar: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
