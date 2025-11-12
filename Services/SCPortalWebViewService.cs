using App.Models;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace App.Services
{
    /// <summary>
    /// Serviço especializado para extração de dados do portal de Santa Catarina usando WebView
    /// Implementa uma abordagem mais robusta para lidar com verificações de segurança e JavaScript
    /// </summary>
    public interface ISCPortalWebViewService
    {
        Task<NFCe?> ExtractNFCeFromSCPortalAsync(WebView webView, string url);
        Task<bool> NavigateAndWaitForLoadAsync(WebView webView, string url, int timeoutSeconds = 30);
        Task<bool> HandleSecurityValidationAsync(WebView webView);
        Task<List<NFCeItem>> ExtractItemsFromSCPageAsync(WebView webView, string nfceId);
    }

    public class SCPortalWebViewService : ISCPortalWebViewService
    {
        private const string SC_PORTAL_DOMAIN = "sat.sef.sc.gov.br";
        private TaskCompletionSource<bool>? _navigationCompletionSource;

        public async Task<NFCe?> ExtractNFCeFromSCPortalAsync(WebView webView, string url)
        {
            try
            {
                Debug.WriteLine($"[SCPortalWebViewService] ===== INICIANDO EXTRAÇÃO PORTAL SC =====");
                Debug.WriteLine($"[SCPortalWebViewService] URL: {url}");

                // Configurar eventos do WebView
                SetupWebViewEvents(webView);

                // Navegar para a URL
                var navigationSuccess = await NavigateAndWaitForLoadAsync(webView, url);
                if (!navigationSuccess)
                {
                    Debug.WriteLine("[SCPortalWebViewService] ❌ Falha na navegação");
                    return null;
                }

                // Aguardar um pouco para JavaScript carregar completamente
                await Task.Delay(2000);

                // Verificar se há validação de segurança
                var hasValidation = await CheckForSecurityValidationAsync(webView);
                if (hasValidation)
                {
                    Debug.WriteLine("[SCPortalWebViewService] Detectada validação de segurança, tentando contornar...");
                    var validationHandled = await HandleSecurityValidationAsync(webView);
                    if (!validationHandled)
                    {
                        Debug.WriteLine("[SCPortalWebViewService] ❌ Não foi possível contornar a validação");
                        return null;
                    }
                    
                    // Aguardar carregamento após validação
                    await Task.Delay(3000);
                }

                // Extrair dados da nota
                var nfceId = ExtractNFCeIdFromUrl(url);
                var nfce = await ExtractNFCeDataAsync(webView, nfceId);

                if (nfce != null)
                {
                    // Extrair itens
                    var items = await ExtractItemsFromSCPageAsync(webView, nfceId);
                    nfce.Itens = items;
                    
                    Debug.WriteLine($"[SCPortalWebViewService] ✅ NFC-e extraída com sucesso!");
                    Debug.WriteLine($"[SCPortalWebViewService]   Emitente: {nfce.NomeEmitente}");
                    Debug.WriteLine($"[SCPortalWebViewService]   Valor: R$ {nfce.ValorTotal:F2}");
                    Debug.WriteLine($"[SCPortalWebViewService]   Itens: {items.Count}");
                }

                return nfce;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewService] Erro na extração: {ex.Message}");
                Debug.WriteLine($"[SCPortalWebViewService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        public async Task<bool> NavigateAndWaitForLoadAsync(WebView webView, string url, int timeoutSeconds = 30)
        {
            try
            {
                _navigationCompletionSource = new TaskCompletionSource<bool>();

                // Iniciar navegação
                webView.Source = new UrlWebViewSource { Url = url };

                // Aguardar conclusão ou timeout
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeoutSeconds));
                var completedTask = await Task.WhenAny(_navigationCompletionSource.Task, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    Debug.WriteLine("[SCPortalWebViewService] ⏰ Timeout na navegação");
                    return false;
                }

                return await _navigationCompletionSource.Task;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewService] Erro na navegação: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> HandleSecurityValidationAsync(WebView webView)
        {
            try
            {
                Debug.WriteLine("[SCPortalWebViewService] Tentando contornar validação de segurança...");

                // Script para clicar no botão de validação
                var clickValidationScript = @"
                    (function() {
                        try {
                            // Procurar botão de validação
                            var buttons = document.querySelectorAll('input[type=""submit""], button, a');
                            for (var i = 0; i < buttons.length; i++) {
                                var btn = buttons[i];
                                var text = btn.textContent || btn.value || btn.innerText || '';
                                if (text.toLowerCase().includes('validar') || 
                                    text.toLowerCase().includes('continuar') ||
                                    text.toLowerCase().includes('prosseguir')) {
                                    btn.click();
                                    return 'clicked';
                                }
                            }
                            
                            // Procurar por links javascript
                            var links = document.querySelectorAll('a[href*=""javascript""]');
                            if (links.length > 0) {
                                links[0].click();
                                return 'clicked';
                            }
                            
                            return 'not_found';
                        } catch (e) {
                            return 'error: ' + e.message;
                        }
                    })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(clickValidationScript);
                Debug.WriteLine($"[SCPortalWebViewService] Resultado da validação: {result}");

                if (result == "clicked")
                {
                    // Aguardar redirecionamento
                    await Task.Delay(5000);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewService] Erro ao lidar com validação: {ex.Message}");
                return false;
            }
        }

        public async Task<List<NFCeItem>> ExtractItemsFromSCPageAsync(WebView webView, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                Debug.WriteLine("[SCPortalWebViewService] Extraindo itens da página SC...");

                var extractionScript = @"
                    (function() {
                        try {
                            var items = [];
                            
                            // Método 1: Procurar por tabelas de produtos
                            var tables = document.querySelectorAll('table');
                            for (var t = 0; t < tables.length; t++) {
                                var table = tables[t];
                                var rows = table.querySelectorAll('tr');
                                
                                for (var i = 1; i < rows.length; i++) { // Pular cabeçalho
                                    var row = rows[i];
                                    var cells = row.querySelectorAll('td, th');
                                    
                                    if (cells.length >= 4) {
                                        var item = {};
                                        var cellTexts = [];
                                        
                                        for (var c = 0; c < cells.length; c++) {
                                            cellTexts.push(cells[c].textContent.trim());
                                        }
                                        
                                        // Procurar por padrões de produto
                                        var hasProduct = false;
                                        var hasValue = false;
                                        
                                        for (var c = 0; c < cellTexts.length; c++) {
                                            var text = cellTexts[c];
                                            
                                            // Verificar se é descrição de produto
                                            if (text.length > 5 && !text.match(/^[\d\s,\.R$]+$/)) {
                                                item.descricao = text;
                                                hasProduct = true;
                                            }
                                            
                                            // Verificar se é código
                                            if (text.match(/^\d{8,}$/)) {
                                                item.codigo = text;
                                            }
                                            
                                            // Verificar se é quantidade
                                            if (text.match(/^\d{1,5}[,\.]\d{1,3}$/)) {
                                                item.quantidade = text.replace(',', '.');
                                            }
                                            
                                            // Verificar se é unidade
                                            if (text.match(/^[A-Z]{2,4}$/)) {
                                                item.unidade = text;
                                            }
                                            
                                            // Verificar se é valor monetário
                                            if (text.match(/\d+[,\.]\d{2}/) && (text.includes('R$') || text.match(/^\d+[,\.]\d{2}$/))) {
                                                var valor = text.replace(/[R$\s]/g, '').replace(',', '.');
                                                if (!item.valorUnitario) {
                                                    item.valorUnitario = valor;
                                                } else {
                                                    item.valorTotal = valor;
                                                }
                                                hasValue = true;
                                            }
                                        }
                                        
                                        if (hasProduct && hasValue && item.descricao) {
                                            items.push(item);
                                        }
                                    }
                                }
                            }
                            
                            // Método 2: Procurar por divs ou spans com dados estruturados
                            if (items.length === 0) {
                                var productDivs = document.querySelectorAll('div, span, p');
                                var currentItem = {};
                                
                                for (var i = 0; i < productDivs.length; i++) {
                                    var div = productDivs[i];
                                    var text = div.textContent.trim();
                                    
                                    // Procurar padrão: PRODUTO (Código: XXXX)
                                    var productMatch = text.match(/([A-Z][A-Z\s\d]+)\s*\(Código:\s*(\d+)\)/i);
                                    if (productMatch) {
                                        if (currentItem.descricao) {
                                            items.push(currentItem);
                                        }
                                        currentItem = {
                                            descricao: productMatch[1].trim(),
                                            codigo: productMatch[2]
                                        };
                                    }
                                    
                                    // Procurar quantidade
                                    var qtyMatch = text.match(/Qtde[:\s]*(\d+[,\.]\d{1,3})/i);
                                    if (qtyMatch && currentItem.descricao) {
                                        currentItem.quantidade = qtyMatch[1].replace(',', '.');
                                    }
                                    
                                    // Procurar unidade
                                    var unitMatch = text.match(/UN[:\s]*([A-Z]{2,4})/i);
                                    if (unitMatch && currentItem.descricao) {
                                        currentItem.unidade = unitMatch[1];
                                    }
                                    
                                    // Procurar valor unitário
                                    var unitValueMatch = text.match(/Vl\.\s*Unit\.[:\s]*(\d+[,\.]\d{2})/i);
                                    if (unitValueMatch && currentItem.descricao) {
                                        currentItem.valorUnitario = unitValueMatch[1].replace(',', '.');
                                    }
                                    
                                    // Procurar valor total
                                    var totalValueMatch = text.match(/Vl\.\s*Total[:\s]*(\d+[,\.]\d{2})/i);
                                    if (totalValueMatch && currentItem.descricao) {
                                        currentItem.valorTotal = totalValueMatch[1].replace(',', '.');
                                    }
                                }
                                
                                if (currentItem.descricao) {
                                    items.push(currentItem);
                                }
                            }
                            
                            return JSON.stringify(items);
                        } catch (e) {
                            return JSON.stringify({error: e.message});
                        }
                    })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(extractionScript);
                Debug.WriteLine($"[SCPortalWebViewService] Resultado da extração: {result}");

                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    var itemsData = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(result);
                    
                    if (itemsData != null)
                    {
                        foreach (var itemData in itemsData)
                        {
                            try
                            {
                                var item = new NFCeItem
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    NFCeId = nfceId,
                                    Categoria = "SC WebView"
                                };

                                if (itemData.ContainsKey("descricao") && itemData["descricao"] != null)
                                    item.Descricao = itemData["descricao"]?.ToString() ?? string.Empty;

                                if (itemData.ContainsKey("codigo") && itemData["codigo"] != null)
                                    item.Codigo = itemData["codigo"]?.ToString() ?? string.Empty;

                                if (itemData.ContainsKey("quantidade") && itemData["quantidade"] != null && decimal.TryParse(itemData["quantidade"]?.ToString(), out var qty))
                                    item.Quantidade = qty;

                                if (itemData.ContainsKey("unidade") && itemData["unidade"] != null)
                                    item.UnidadeMedida = itemData["unidade"]?.ToString() ?? string.Empty;

                                if (itemData.ContainsKey("valorUnitario") && itemData["valorUnitario"] != null && decimal.TryParse(itemData["valorUnitario"]?.ToString(), out var unitValue))
                                    item.ValorUnitario = unitValue;

                                if (itemData.ContainsKey("valorTotal") && itemData["valorTotal"] != null && decimal.TryParse(itemData["valorTotal"]?.ToString(), out var totalValue))
                                    item.ValorTotal = totalValue;

                                // Validar se tem dados mínimos
                                if (!string.IsNullOrEmpty(item.Descricao) && item.ValorTotal > 0)
                                {
                                    items.Add(item);
                                    Debug.WriteLine($"[SCPortalWebViewService] ✅ Item extraído: {item.Descricao} - R$ {item.ValorTotal:F2}");
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"[SCPortalWebViewService] Erro ao processar item: {ex.Message}");
                            }
                        }
                    }
                }

                Debug.WriteLine($"[SCPortalWebViewService] Total de itens extraídos: {items.Count}");
                return items;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewService] Erro na extração de itens: {ex.Message}");
                return items;
            }
        }

        private async Task<bool> CheckForSecurityValidationAsync(WebView webView)
        {
            try
            {
                var checkScript = @"
                    (function() {
                        var title = document.title || '';
                        var body = document.body ? document.body.textContent : '';
                        
                        if (title.includes('Verificação') || 
                            body.includes('Validar') || 
                            body.includes('verificação') ||
                            body.includes('prosseguimento')) {
                            return 'validation_required';
                        }
                        
                        return 'no_validation';
                    })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(checkScript);
                return result == "validation_required";
            }
            catch
            {
                return false;
            }
        }

        private async Task<NFCe?> ExtractNFCeDataAsync(WebView webView, string nfceId)
        {
            try
            {
                var extractionScript = @"
                    (function() {
                        try {
                            var nfce = {};
                            
                            // Extrair informações básicas da página
                            var allText = document.body ? document.body.textContent : '';
                            
                            // Procurar emitente
                            var emitenteMatch = allText.match(/Razão Social[:\s]*([^\\n\\r]+)/i) ||
                                              allText.match(/CNPJ[:\s]*[\d\.\/\-]+[\\s]*([^\\n\\r]+)/i);
                            if (emitenteMatch) {
                                nfce.emitente = emitenteMatch[1].trim();
                            }
                            
                            // Procurar data
                            var dataMatch = allText.match(/(\d{2}\/\d{2}\/\d{4})/);
                            if (dataMatch) {
                                nfce.dataEmissao = dataMatch[1];
                            }
                            
                            // Procurar valor total
                            var valorMatch = allText.match(/Total[:\s]*R?\$?\s*(\d+[,\.]\d{2})/i);
                            if (valorMatch) {
                                nfce.valorTotal = valorMatch[1].replace(',', '.');
                            }
                            
                            return JSON.stringify(nfce);
                        } catch (e) {
                            return JSON.stringify({error: e.message});
                        }
                    })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(extractionScript);
                
                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    var nfceData = JsonSerializer.Deserialize<Dictionary<string, object>>(result);
                    
                    var nfce = new NFCe
                    {
                        Id = nfceId,
                        ChaveAcesso = nfceId,
                        UF = "SC"
                    };

                    if (nfceData.ContainsKey("emitente") && nfceData["emitente"] != null)
                        nfce.NomeEmitente = nfceData["emitente"]?.ToString() ?? string.Empty;

                    if (nfceData.ContainsKey("dataEmissao") && nfceData["dataEmissao"] != null && DateTime.TryParse(nfceData["dataEmissao"].ToString(), out var data))
                        nfce.DataEmissao = data;

                    if (nfceData.ContainsKey("valorTotal") && nfceData["valorTotal"] != null && decimal.TryParse(nfceData["valorTotal"]?.ToString(), out var valorTotal))
                        nfce.ValorTotal = valorTotal;

                    return nfce;
                }

                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCPortalWebViewService] Erro ao extrair dados NFC-e: {ex.Message}");
                return null;
            }
        }

        private void SetupWebViewEvents(WebView webView)
        {
            webView.Navigated += (sender, e) =>
            {
                Debug.WriteLine($"[SCPortalWebViewService] Navegação concluída: {e.Url}");
                _navigationCompletionSource?.SetResult(e.Result == WebNavigationResult.Success);
            };

            webView.Navigating += (sender, e) =>
            {
                Debug.WriteLine($"[SCPortalWebViewService] Navegando para: {e.Url}");
            };
        }

        private string ExtractNFCeIdFromUrl(string url)
        {
            try
            {
                var uri = new Uri(url);
                var query = uri.Query;
                
                // Extrair parâmetro p
                var match = System.Text.RegularExpressions.Regex.Match(query, @"[?&]p=([^&]+)");
                if (match.Success)
                {
                    var pValue = match.Groups[1].Value;
                    var parts = pValue.Split('|');
                    if (parts.Length > 0)
                    {
                        return parts[0]; // Primeira parte é a chave
                    }
                }

                return Guid.NewGuid().ToString();
            }
            catch
            {
                return Guid.NewGuid().ToString();
            }
        }
    }
}
