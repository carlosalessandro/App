using App.Models;
using App.Services;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace App.ViewModels
{
    [QueryProperty(nameof(NFCeId), "NFCeId")]
    public class ItemListViewModel : INotifyPropertyChanged
    {
        private readonly NFCeService _nfceService;
        private string _nfceId = string.Empty;
        private NFCe? _currentNFCe;
        private bool _isBusy;
        private string _statusMessage = string.Empty;
        private ObservableCollection<NFCeItem> _items = new ObservableCollection<NFCeItem>();
        private ObservableCollection<NFCeItem> _allItems = new ObservableCollection<NFCeItem>();
        private bool _showWebViewOption = false;
        private bool _showItemsList = true;
        private string _searchText = string.Empty;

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

        public ObservableCollection<NFCeItem> Items
        {
            get => _items;
            set
            {
                if (_items != value)
                {
                    _items = value;
                    OnPropertyChanged();
                }
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged();
                    FilterItems();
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

        public bool ShowWebViewOption
        {
            get => _showWebViewOption;
            set
            {
                if (_showWebViewOption != value)
                {
                    _showWebViewOption = value;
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

        public ICommand SwitchToWebViewCommand { get; }

        public ItemListViewModel(NFCeService nfceService)
        {
            _nfceService = nfceService ?? throw new ArgumentNullException(nameof(nfceService));
            Items = new ObservableCollection<NFCeItem>();
            SwitchToWebViewCommand = new Command(async () => await SwitchToWebView());
        }

        private async Task LoadNFCeAsync()
        {
            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ===== INICIANDO LoadNFCeAsync =====");
            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] NFCeId recebido: {NFCeId}");

            if (string.IsNullOrEmpty(NFCeId))
            {
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ERRO: NFCeId está vazio!");
                StatusMessage = "❌ Erro: ID da nota não foi informado";
                return;
            }

            IsBusy = true;
            StatusMessage = "🔄 Carregando dados da NFC-e...";

            try
            {
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Chamando GetNFCeWithItemsAsync para ID: {NFCeId}");
                CurrentNFCe = await _nfceService.GetNFCeWithItemsAsync(NFCeId);

                if (CurrentNFCe != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] NFC-e encontrada!");
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   ID: {CurrentNFCe.Id}");
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   Emitente: {CurrentNFCe.NomeEmitente}");
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   CNPJ: {CurrentNFCe.CNPJ}");
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   Valor: R$ {CurrentNFCe.ValorTotal:F2}");
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   Total de Itens: {CurrentNFCe.Itens?.Count ?? 0}");

                    Items.Clear();
                    _allItems.Clear();

                    if (CurrentNFCe.Itens != null && CurrentNFCe.Itens.Any())
                    {
                        System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Adicionando {CurrentNFCe.Itens.Count} itens à lista...");
                        int index = 1;
                        foreach (var item in CurrentNFCe.Itens)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]   Item {index}:");
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]     Código: {item.Codigo}");
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]     Descrição: {item.Descricao}");
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]     Quantidade: {item.Quantidade}");
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]     Valor Unit: R$ {item.ValorUnitario:F2}");
                            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel]     Valor Total: R$ {item.ValorTotal:F2}");
                            Items.Add(item);
                            _allItems.Add(item);
                            index++;
                        }
                        System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ✅ {Items.Count} itens adicionados com sucesso!");
                        StatusMessage = $"✅ Nota fiscal de {CurrentNFCe.NomeEmitente} carregada com {Items.Count} item(ns).";
                        ShowItemsList = true;
                        ShowWebViewOption = false;
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ⚠️ AVISO: NFC-e não possui itens!");
                        StatusMessage = "⚠️ Esta nota não possui itens cadastrados.";
                        ShowItemsList = false;
                        ShowWebViewOption = true;
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ❌ ERRO: NFC-e não encontrada no banco de dados!");
                    StatusMessage = "❌ Não foi possível encontrar a NFC-e solicitada.";
                    ShowWebViewOption = false;
                    ShowItemsList = false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ===== EXCEÇÃO CAPTURADA =====");
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Tipo: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Mensagem: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] StackTrace: {ex.StackTrace}");
                StatusMessage = $"❌ Erro ao carregar dados: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] ===== FIM LoadNFCeAsync =====");
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Total de itens no ObservableCollection: {Items.Count}");
            }
        }

        private void FilterItems()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SearchText))
                {
                    // Se não há texto de busca, mostrar todos os itens
                    Items = new ObservableCollection<NFCeItem>(_allItems);
                }
                else
                {
                    // Filtrar itens baseado no texto de busca
                    var filtered = _allItems.Where(item =>
                        (item.Descricao?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (item.Codigo?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (item.Categoria?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
                    ).ToList();

                    Items = new ObservableCollection<NFCeItem>(filtered);
                    System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Filtro aplicado: '{SearchText}' - {Items.Count} de {_allItems.Count} itens");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Erro ao filtrar itens: {ex.Message}");
            }
        }

        private async Task SwitchToWebView()
        {
            System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Alternando para modo WebView...");

            if (string.IsNullOrEmpty(NFCeId))
            {
                StatusMessage = "❌ ID da NFC-e não disponível";
                return;
            }

            try
            {
                // Navegar para a página WebView
                await Shell.Current.GoToAsync($"itemlistwebview?NFCeId={NFCeId}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ItemListViewModel] Erro ao navegar para WebView: {ex.Message}");
                StatusMessage = $"❌ Erro ao abrir WebView: {ex.Message}";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
