using App.Models;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace App.Services
{
    /// <summary>
    /// Serviço Selenium para extração robusta de dados HTML do portal SC
    /// Oferece maior controle e precisão na extração de dados
    /// </summary>
    public interface ISeleniumNFCeService
    {
        Task<NFCe?> ExtractNFCeFromPortalAsync(string url);
        Task<List<NFCeItem>> ExtractItemsFromHtml(string html, string nfceId);
        void ConfigureChromeOptions(ChromeOptions options);
        Task<bool> HandleSecurityValidationAsync(IWebDriver driver);
    }

    public class SeleniumNFCeService : ISeleniumNFCeService, IDisposable
    {
        private IWebDriver? _driver;
        private readonly WebDriverWait _wait;
        private bool _disposed = false;

        public SeleniumNFCeService()
        {
            InitializeDriver();
            _wait = new WebDriverWait(_driver!, TimeSpan.FromSeconds(30));
        }

        public async Task<NFCe?> ExtractNFCeFromPortalAsync(string url)
        {
            try
            {
                Debug.WriteLine($"[SeleniumNFCeService] ===== INICIANDO EXTRAÇÃO COM SELENIUM =====");
                Debug.WriteLine($"[SeleniumNFCeService] URL: {url}");

                if (_driver == null)
                {
                    Debug.WriteLine("[SeleniumNFCeService] ❌ Driver não inicializado");
                    return null;
                }

                // Navegar para a URL
                _driver.Navigate().GoToUrl(url);
                Debug.WriteLine("[SeleniumNFCeService] ✅ Navegação iniciada");

                // Aguardar carregamento da página
                await Task.Delay(3000);

                // Verificar se há validação de segurança
                var hasValidation = await CheckForSecurityValidationAsync();
                if (hasValidation)
                {
                    Debug.WriteLine("[SeleniumNFCeService] 🔒 Detectada validação de segurança");
                    var validationHandled = await HandleSecurityValidationAsync(_driver);
                    
                    if (validationHandled)
                    {
                        Debug.WriteLine("[SeleniumNFCeService] ✅ Validação contornada com sucesso");
                        // Aguardar redirecionamento
                        await Task.Delay(5000);
                    }
                    else
                    {
                        Debug.WriteLine("[SeleniumNFCeService] ❌ Falha ao contornar validação");
                        return null;
                    }
                }

                // Aguardar elementos da nota fiscal carregarem
                try
                {
                    _wait.Until(driver => 
                        driver.FindElements(By.TagName("table")).Count > 0 ||
                        driver.FindElements(By.XPath("//*[contains(text(), 'NFC-e') or contains(text(), 'NOTA FISCAL')]")).Count > 0
                    );
                    Debug.WriteLine("[SeleniumNFCeService] ✅ Elementos da nota fiscal detectados");
                }
                catch (WebDriverTimeoutException)
                {
                    Debug.WriteLine("[SeleniumNFCeService] ⏰ Timeout aguardando elementos da nota");
                }

                // Extrair HTML completo da página
                var pageHtml = _driver.PageSource;
                Debug.WriteLine($"[SeleniumNFCeService] 📄 HTML extraído: {pageHtml.Length} caracteres");

                // Extrair dados básicos da NFC-e
                var nfce = ExtractBasicNFCeData(pageHtml, url);
                
                if (nfce != null)
                {
                    // Extrair itens da nota
                    var nfceId = ExtractNFCeIdFromUrl(url);
                    var items = ExtractItemsFromHtml(pageHtml, nfceId);
                    nfce.Itens = items;

                    Debug.WriteLine($"[SeleniumNFCeService] ✅ Extração concluída:");
                    Debug.WriteLine($"[SeleniumNFCeService]   Emitente: {nfce.NomeEmitente}");
                    Debug.WriteLine($"[SeleniumNFCeService]   Valor Total: R$ {nfce.ValorTotal:F2}");
                    Debug.WriteLine($"[SeleniumNFCeService]   Itens: {items.Count}");
                }

                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] ❌ Erro na extração: {ex.Message}");
                Debug.WriteLine($"[SeleniumNFCeService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        public List<NFCeItem> ExtractItemsFromHtml(string html, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                Debug.WriteLine("[SeleniumNFCeService] 🔍 Extraindo itens do HTML...");

                // Estratégia 1: Extração por tabelas
                items.AddRange(ExtractItemsFromTables(html, nfceId));

                // Estratégia 2: Extração por padrões de texto (se tabelas não funcionaram)
                if (items.Count == 0)
                {
                    Debug.WriteLine("[SeleniumNFCeService] 📝 Tentando extração por padrões de texto...");
                    items.AddRange(ExtractItemsFromTextPatterns(html, nfceId));
                }

                // Estratégia 3: Extração por estruturas específicas do SC
                if (items.Count == 0)
                {
                    Debug.WriteLine("[SeleniumNFCeService] 🎯 Tentando extração por estruturas específicas SC...");
                    items.AddRange(ExtractItemsFromSCStructure(html, nfceId));
                }

                Debug.WriteLine($"[SeleniumNFCeService] ✅ Total de itens extraídos: {items.Count}");

                // Log dos itens extraídos
                foreach (var item in items)
                {
                    Debug.WriteLine($"[SeleniumNFCeService]   • {item.Descricao} - Qtd: {item.Quantidade} - R$ {item.ValorTotal:F2}");
                }

                return items;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] ❌ Erro na extração de itens: {ex.Message}");
                return items;
            }
        }

        public async Task<bool> HandleSecurityValidationAsync(IWebDriver driver)
        {
            try
            {
                Debug.WriteLine("[SeleniumNFCeService] 🔓 Tentando contornar validação de segurança...");

                // Procurar botões de validação
                var validationButtons = new[]
                {
                    By.XPath("//input[@type='submit' and contains(@value, 'Validar')]"),
                    By.XPath("//button[contains(text(), 'Validar')]"),
                    By.XPath("//a[contains(text(), 'Validar')]"),
                    By.XPath("//input[@type='submit' and contains(@value, 'Continuar')]"),
                    By.XPath("//button[contains(text(), 'Continuar')]"),
                    By.XPath("//a[contains(text(), 'Continuar')]"),
                    By.XPath("//a[contains(@href, 'javascript:')]")
                };

                foreach (var buttonSelector in validationButtons)
                {
                    try
                    {
                        var button = driver.FindElement(buttonSelector);
                        if (button.Displayed && button.Enabled)
                        {
                            Debug.WriteLine($"[SeleniumNFCeService] 🖱️ Clicando em botão de validação: {button.TagName}");
                            button.Click();
                            
                            // Aguardar redirecionamento
                            await Task.Delay(3000);
                            return true;
                        }
                    }
                    catch (NoSuchElementException)
                    {
                        // Continuar procurando
                        continue;
                    }
                }

                Debug.WriteLine("[SeleniumNFCeService] ❌ Nenhum botão de validação encontrado");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] ❌ Erro ao lidar com validação: {ex.Message}");
                return false;
            }
        }

        public void ConfigureChromeOptions(ChromeOptions options)
        {
            // Configurações para melhor performance e compatibilidade
            options.AddArgument("--headless"); // Executar sem interface gráfica
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-dev-shm-usage");
            options.AddArgument("--disable-gpu");
            options.AddArgument("--window-size=1920,1080");
            options.AddArgument("--disable-extensions");
            options.AddArgument("--disable-plugins");
            options.AddArgument("--disable-images"); // Não carregar imagens para performance
            options.AddArgument("--disable-javascript-harmony-shipping");
            options.AddArgument("--disable-background-timer-throttling");
            options.AddArgument("--disable-renderer-backgrounding");
            options.AddArgument("--disable-backgrounding-occluded-windows");
            
            // User agent para evitar detecção de bot
            options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            
            // Configurações de timeout
            // PageLoadTimeout e ImplicitWaitTimeout foram removidos nas versões mais recentes do Selenium
            // Os timeouts serão configurados diretamente no driver após sua inicialização
        }

        private void InitializeDriver()
        {
            try
            {
                var options = new ChromeOptions();
                ConfigureChromeOptions(options);

                _driver = new ChromeDriver(options);
                _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
                Debug.WriteLine("[SeleniumNFCeService] ✅ Chrome driver inicializado");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] ❌ Erro ao inicializar driver: {ex.Message}");
                throw;
            }
        }

        private async Task<bool> CheckForSecurityValidationAsync()
        {
            try
            {
                if (_driver == null) return false;

                var pageSource = _driver.PageSource;
                var title = _driver.Title;

                var hasValidation = title.Contains("Verificação") ||
                                   title.Contains("verificação") ||
                                   pageSource.Contains("Validar") ||
                                   pageSource.Contains("prosseguimento") ||
                                   pageSource.Contains("verificação para prosseguimento");

                return hasValidation;
            }
            catch
            {
                return false;
            }
        }

        private NFCe? ExtractBasicNFCeData(string html, string url)
        {
            try
            {
                var nfce = new NFCe
                {
                    Id = Guid.NewGuid().ToString(),
                    ChaveAcesso = ExtractNFCeIdFromUrl(url),
                    UF = "SC"
                };

                // Extrair emitente
                var emitentePatterns = new[]
                {
                    @"Razão Social[:\s]*([^\n\r<>]+)",
                    @"CNPJ[:\s]*[\d\.\/-]+[\s]*([^\n\r<>]+)",
                    @"Emitente[:\s]*([^\n\r<>]+)",
                    @"<td[^>]*>([^<]+)</td>[\s]*<td[^>]*>[\d\.\/-]+</td>"
                };

                foreach (var pattern in emitentePatterns)
                {
                    var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                    if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
                    {
                        nfce.NomeEmitente = match.Groups[1].Value.Trim();
                        break;
                    }
                }

                // Extrair data de emissão
                var dataMatch = Regex.Match(html, @"(\d{2}/\d{2}/\d{4})", RegexOptions.IgnoreCase);
                if (dataMatch.Success && DateTime.TryParse(dataMatch.Groups[1].Value, out var data))
                {
                    nfce.DataEmissao = data;
                }

                // Extrair valor total
                var valorPatterns = new[]
                {
                    @"Total[:\s]*R?\$?\s*(\d+[,\.]\d{2})",
                    @"Valor Total[:\s]*R?\$?\s*(\d+[,\.]\d{2})",
                    @"TOTAL GERAL[:\s]*R?\$?\s*(\d+[,\.]\d{2})"
                };

                foreach (var pattern in valorPatterns)
                {
                    var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                    if (match.Success && decimal.TryParse(match.Groups[1].Value.Replace(',', '.'), out var valor))
                    {
                        nfce.ValorTotal = valor;
                        break;
                    }
                }

                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] Erro ao extrair dados básicos: {ex.Message}");
                return null;
            }
        }

        private List<NFCeItem> ExtractItemsFromTables(string html, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                // Usar regex para encontrar tabelas e suas células
                var tablePattern = @"<table[^>]*>(.*?)</table>";
                var rowPattern = @"<tr[^>]*>(.*?)</tr>";
                var cellPattern = @"<t[dh][^>]*>(.*?)</t[dh]>";

                var tableMatches = Regex.Matches(html, tablePattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);

                foreach (Match tableMatch in tableMatches)
                {
                    var tableContent = tableMatch.Groups[1].Value;
                    var rowMatches = Regex.Matches(tableContent, rowPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);

                    foreach (Match rowMatch in rowMatches)
                    {
                        var rowContent = rowMatch.Groups[1].Value;
                        var cellMatches = Regex.Matches(rowContent, cellPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);

                        if (cellMatches.Count >= 4) // Mínimo de colunas para ser um item
                        {
                            var cellTexts = new List<string>();
                            foreach (Match cellMatch in cellMatches)
                            {
                                var cellText = Regex.Replace(cellMatch.Groups[1].Value, @"<[^>]+>", "").Trim();
                                cellTexts.Add(cellText);
                            }

                            var item = ParseItemFromCells(cellTexts, nfceId);
                            if (item != null)
                            {
                                items.Add(item);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] Erro na extração por tabelas: {ex.Message}");
            }

            return items;
        }

        private List<NFCeItem> ExtractItemsFromTextPatterns(string html, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                // Remover tags HTML
                var plainText = Regex.Replace(html, @"<[^>]+>", " ");
                plainText = Regex.Replace(plainText, @"\s+", " ");

                // Padrões específicos para o portal SC
                var itemPatterns = new[]
                {
                    @"([A-Z][A-Z\s\d]+)\s*\(Código:\s*(\d+)\).*?Qtde[:\s]*(\d+[,\.]\d{1,3}).*?UN[:\s]*([A-Z]{2,4}).*?Vl\.\s*Unit\.[:\s]*(\d+[,\.]\d{2}).*?Vl\.\s*Total[:\s]*(\d+[,\.]\d{2})",
                    @"(\d+)\s+([A-Z][A-Z\s\d]+)\s+(\d+[,\.]\d{1,3})\s+([A-Z]{2,4})\s+(\d+[,\.]\d{2})\s+(\d+[,\.]\d{2})",
                    @"([A-Z][A-Z\s\d]{5,})\s+(\d+[,\.]\d{1,3})\s+(\d+[,\.]\d{2})\s+(\d+[,\.]\d{2})"
                };

                foreach (var pattern in itemPatterns)
                {
                    var matches = Regex.Matches(plainText, pattern, RegexOptions.IgnoreCase);
                    foreach (Match match in matches)
                    {
                        var item = ParseItemFromRegexMatch(match, nfceId);
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }

                    if (items.Count > 0) break; // Se encontrou itens, não precisa tentar outros padrões
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] Erro na extração por padrões: {ex.Message}");
            }

            return items;
        }

        private List<NFCeItem> ExtractItemsFromSCStructure(string html, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                // Padrões específicos da estrutura HTML do portal SC
                var scPatterns = new[]
                {
                    @"<div[^>]*class[^>]*produto[^>]*>.*?<span[^>]*>([^<]+)</span>.*?<span[^>]*>(\d+[,\.]\d{2})</span>",
                    @"<tr[^>]*>.*?<td[^>]*>([A-Z][A-Z\s\d]+)</td>.*?<td[^>]*>(\d+[,\.]\d{1,3})</td>.*?<td[^>]*>(\d+[,\.]\d{2})</td>.*?<td[^>]*>(\d+[,\.]\d{2})</td>",
                    @"produto[^>]*>([^<]+)<.*?quantidade[^>]*>(\d+[,\.]\d{1,3})<.*?valor[^>]*>(\d+[,\.]\d{2})<"
                };

                foreach (var pattern in scPatterns)
                {
                    var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
                    foreach (Match match in matches)
                    {
                        var item = new NFCeItem
                        {
                            Id = Guid.NewGuid().ToString(),
                            NFCeId = nfceId,
                            Categoria = "Selenium SC"
                        };

                        if (match.Groups.Count >= 2)
                        {
                            item.Descricao = match.Groups[1].Value.Trim();
                        }

                        if (match.Groups.Count >= 3 && decimal.TryParse(match.Groups[2].Value.Replace(',', '.'), out var qty))
                        {
                            item.Quantidade = qty;
                        }

                        if (match.Groups.Count >= 4 && decimal.TryParse(match.Groups[3].Value.Replace(',', '.'), out var unitValue))
                        {
                            item.ValorUnitario = unitValue;
                        }

                        if (match.Groups.Count >= 5 && decimal.TryParse(match.Groups[4].Value.Replace(',', '.'), out var totalValue))
                        {
                            item.ValorTotal = totalValue;
                        }

                        // Validar se tem dados mínimos
                        if (!string.IsNullOrEmpty(item.Descricao) && item.ValorTotal > 0)
                        {
                            items.Add(item);
                        }
                    }

                    if (items.Count > 0) break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SeleniumNFCeService] Erro na extração por estrutura SC: {ex.Message}");
            }

            return items;
        }

        private NFCeItem? ParseItemFromCells(List<string> cells, string nfceId)
        {
            try
            {
                var item = new NFCeItem
                {
                    Id = Guid.NewGuid().ToString(),
                    NFCeId = nfceId,
                    Categoria = "Selenium Table"
                };

                // Analisar cada célula para identificar o tipo de dado
                foreach (var cell in cells)
                {
                    if (string.IsNullOrWhiteSpace(cell)) continue;

                    // Descrição (texto longo sem números no início)
                    if (cell.Length > 5 && !Regex.IsMatch(cell, @"^[\d\s,\.R$]+$") && string.IsNullOrEmpty(item.Descricao))
                    {
                        item.Descricao = cell;
                    }
                    // Código (números longos)
                    else if (Regex.IsMatch(cell, @"^\d{8,}$") && string.IsNullOrEmpty(item.Codigo))
                    {
                        item.Codigo = cell;
                    }
                    // Quantidade (decimal com 1-3 casas)
                    else if (Regex.IsMatch(cell, @"^\d{1,5}[,\.]\d{1,3}$") && item.Quantidade == 0)
                    {
                        if (decimal.TryParse(cell.Replace(',', '.'), out var qty))
                            item.Quantidade = qty;
                    }
                    // Unidade (2-4 letras maiúsculas)
                    else if (Regex.IsMatch(cell, @"^[A-Z]{2,4}$") && string.IsNullOrEmpty(item.UnidadeMedida))
                    {
                        item.UnidadeMedida = cell;
                    }
                    // Valores monetários
                    else if (Regex.IsMatch(cell, @"\d+[,\.]\d{2}") && (cell.Contains("R$") || Regex.IsMatch(cell, @"^\d+[,\.]\d{2}$")))
                    {
                        var valor = cell.Replace("R$", "").Replace(" ", "").Replace(',', '.');
                        if (decimal.TryParse(valor, out var value))
                        {
                            if (item.ValorUnitario == 0)
                                item.ValorUnitario = value;
                            else if (item.ValorTotal == 0)
                                item.ValorTotal = value;
                        }
                    }
                }

                // Validar se tem dados mínimos
                if (!string.IsNullOrEmpty(item.Descricao) && item.ValorTotal > 0)
                {
                    return item;
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private NFCeItem? ParseItemFromRegexMatch(Match match, string nfceId)
        {
            try
            {
                var item = new NFCeItem
                {
                    Id = Guid.NewGuid().ToString(),
                    NFCeId = nfceId,
                    Categoria = "Selenium Regex"
                };

                // Adaptar baseado no número de grupos capturados
                if (match.Groups.Count >= 3)
                {
                    item.Descricao = match.Groups[1].Value.Trim();
                    
                    if (match.Groups.Count >= 4 && decimal.TryParse(match.Groups[2].Value.Replace(',', '.'), out var qty))
                        item.Quantidade = qty;
                    
                    if (match.Groups.Count >= 5 && decimal.TryParse(match.Groups[3].Value.Replace(',', '.'), out var unitValue))
                        item.ValorUnitario = unitValue;
                    
                    if (match.Groups.Count >= 6 && decimal.TryParse(match.Groups[4].Value.Replace(',', '.'), out var totalValue))
                        item.ValorTotal = totalValue;
                }

                return !string.IsNullOrEmpty(item.Descricao) && item.ValorTotal > 0 ? item : null;
            }
            catch
            {
                return null;
            }
        }

        private string ExtractNFCeIdFromUrl(string url)
        {
            try
            {
                var uri = new Uri(url);
                var query = uri.Query;
                
                var match = Regex.Match(query, @"[?&]p=([^&]+)");
                if (match.Success)
                {
                    var pValue = match.Groups[1].Value;
                    var parts = pValue.Split('|');
                    if (parts.Length > 0)
                    {
                        return parts[0];
                    }
                }

                return Guid.NewGuid().ToString();
            }
            catch
            {
                return Guid.NewGuid().ToString();
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                try
                {
                    _driver?.Quit();
                    _driver?.Dispose();
                    Debug.WriteLine("[SeleniumNFCeService] ✅ Driver finalizado");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[SeleniumNFCeService] ⚠️ Erro ao finalizar driver: {ex.Message}");
                }
                finally
                {
                    _driver = null;
                    _disposed = true;
                }
            }
        }

        Task<List<NFCeItem>> ISeleniumNFCeService.ExtractItemsFromHtml(string html, string nfceId)
        {
            throw new NotImplementedException();
        }

        ~SeleniumNFCeService()
        {
            Dispose(false);
        }
    }
}
