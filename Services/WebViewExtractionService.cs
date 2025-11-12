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
    public interface IWebViewExtractionService
    {
        Task<List<NFCeItem>> ExtractItemsFromWebViewAsync(WebView webView, string nfceId);
        Task<NFCe?> ExtractNFCeDataFromWebViewAsync(WebView webView, string nfceId);
        string GenerateExtractionScript();
        string GenerateDetailedExtractionScript();
    }

    public class WebViewExtractionService : IWebViewExtractionService
    {
        public async Task<List<NFCeItem>> ExtractItemsFromWebViewAsync(WebView webView, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                Debug.WriteLine($"[WebViewExtractionService] Iniciando extração de itens para NFC-e: {nfceId}");

                // Tentar primeiro com script detalhado
                var detailedScript = GenerateDetailedExtractionScript();
                var result = await webView.EvaluateJavaScriptAsync(detailedScript);

                if (!string.IsNullOrEmpty(result) && result != "null" && result != "[]")
                {
                    items = await ParseExtractionResult(result, nfceId);
                }

                // Se não funcionou, tentar script básico
                if (items.Count == 0)
                {
                    Debug.WriteLine("[WebViewExtractionService] Script detalhado não retornou itens, tentando script básico...");
                    var basicScript = GenerateExtractionScript();
                    result = await webView.EvaluateJavaScriptAsync(basicScript);

                    if (!string.IsNullOrEmpty(result) && result != "null" && result != "[]")
                    {
                        items = await ParseExtractionResult(result, nfceId);
                    }
                }

                // Fallback: criar item baseado no valor total da página
                if (items.Count == 0)
                {
                    Debug.WriteLine("[WebViewExtractionService] Nenhum item extraído, criando item fallback...");
                    var fallbackItem = await CreateFallbackItem(webView, nfceId);
                    if (fallbackItem != null)
                    {
                        items.Add(fallbackItem);
                    }
                }

                Debug.WriteLine($"[WebViewExtractionService] Extração concluída. {items.Count} itens encontrados");
                return items;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WebViewExtractionService] Erro na extração: {ex.Message}");
                Debug.WriteLine($"[WebViewExtractionService] StackTrace: {ex.StackTrace}");
                return items;
            }
        }

        public async Task<NFCe?> ExtractNFCeDataFromWebViewAsync(WebView webView, string nfceId)
        {
            try
            {
                Debug.WriteLine($"[WebViewExtractionService] Extraindo dados da NFC-e: {nfceId}");

                var script = @"
                (function() {
                    var data = {
                        cnpj: '',
                        nomeEmitente: '',
                        estabelecimento: '',
                        dataEmissao: '',
                        valorTotal: 0
                    };

                    // Procurar CNPJ
                    var cnpjPatterns = [
                        /CNPJ[:\s]*(\d{2}\.?\d{3}\.?\d{3}\/?\d{4}-?\d{2})/i,
                        /(\d{2}\.?\d{3}\.?\d{3}\/?\d{4}-?\d{2})/
                    ];

                    var pageText = document.body.innerText || document.body.textContent || '';

                    for (var i = 0; i < cnpjPatterns.length; i++) {
                        var match = pageText.match(cnpjPatterns[i]);
                        if (match) {
                            data.cnpj = match[1] || match[0];
                            break;
                        }
                    }

                    // Procurar nome do emitente
                    var emitenteSelectors = [
                        'td:contains(""Razão Social"")',
                        'span:contains(""Razão Social"")',
                        'div:contains(""Razão Social"")',
                        '.emitente',
                        '.razao-social'
                    ];

                    for (var i = 0; i < emitenteSelectors.length; i++) {
                        var elements = document.querySelectorAll(emitenteSelectors[i]);
                        for (var j = 0; j < elements.length; j++) {
                            var nextElement = elements[j].nextElementSibling;
                            if (nextElement) {
                                data.nomeEmitente = nextElement.innerText || nextElement.textContent || '';
                                if (data.nomeEmitente.trim()) break;
                            }
                        }
                        if (data.nomeEmitente.trim()) break;
                    }

                    // Procurar valor total
                    var valorMatch = pageText.match(/(?:Total|TOTAL)[^0-9]*R?\$?\s*(\d{1,10}[,\.]\d{2})/i);
                    if (valorMatch) {
                        data.valorTotal = parseFloat(valorMatch[1].replace(',', '.'));
                    }

                    // Procurar data de emissão
                    var dataMatch = pageText.match(/(\d{2}\/\d{2}\/\d{4})/);
                    if (dataMatch) {
                        data.dataEmissao = dataMatch[1];
                    }

                    return JSON.stringify(data);
                })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(script);

                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    var data = JsonSerializer.Deserialize<Dictionary<string, object>>(result);

                    var nfce = new NFCe
                    {
                        Id = nfceId,
                        CNPJ = data.TryGetValue("cnpj", out var cnpj) ? cnpj?.ToString() ?? "" : "",
                        NomeEmitente = data.TryGetValue("nomeEmitente", out var nome) ? nome?.ToString() ?? "Estabelecimento" : "Estabelecimento",
                        Estabelecimento = data.TryGetValue("estabelecimento", out var est) ? est?.ToString() ?? "" : "",
                        DataEmissao = DateTime.TryParse(data.TryGetValue("dataEmissao", out var dt) ? dt?.ToString() : "", out var parsedDate) ? parsedDate : DateTime.Now,
                        ValorTotal = data.TryGetValue("valorTotal", out var valor) ? Convert.ToDecimal(valor) : 0m
                    };

                    Debug.WriteLine($"[WebViewExtractionService] NFC-e extraída: {nfce.NomeEmitente} - R$ {nfce.ValorTotal:F2}");
                    return nfce;
                }

                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WebViewExtractionService] Erro ao extrair dados da NFC-e: {ex.Message}");
                return null;
            }
        }

        public string GenerateExtractionScript()
        {
            return @"
            (function() {
                var items = [];

                // Função para limpar texto
                function cleanText(text) {
                    return (text || '').replace(/<[^>]+>/g, '').replace(/\s+/g, ' ').trim();
                }

                // Função para extrair valor monetário
                function extractValue(text) {
                    var match = text.match(/R?\$?\s*(\d{1,10}[,\.]\d{2})/);
                    return match ? parseFloat(match[1].replace(',', '.')) : 0;
                }

                // Procurar em todas as tabelas
                var tables = document.querySelectorAll('table');

                for (var t = 0; t < tables.length; t++) {
                    var table = tables[t];
                    var rows = table.querySelectorAll('tr');

                    for (var r = 0; r < rows.length; r++) {
                        var row = rows[r];
                        var cells = row.querySelectorAll('td');

                        if (cells.length >= 3) {
                            var cellTexts = Array.from(cells).map(cell => cleanText(cell.innerText || cell.textContent));

                            // Verificar se é uma linha de produto
                            var hasText = cellTexts.some(text => text.length > 10 && !/^[\d\s\.,R$]+$/.test(text));
                            var hasValue = cellTexts.some(text => /R?\$?\s*\d+[,\.]\d{2}/.test(text));

                            if (hasText && hasValue) {
                                var item = {
                                    codigo: (items.length + 1).toString().padStart(3, '0'),
                                    descricao: '',
                                    quantidade: 1,
                                    unidadeMedida: 'UN',
                                    valorUnitario: 0,
                                    valorTotal: 0,
                                    categoria: 'WebView'
                                };

                                // Identificar campos
                                for (var c = 0; c < cellTexts.length; c++) {
                                    var text = cellTexts[c];

                                    // Descrição (texto longo)
                                    if (text.length > 10 && !/^[\d\s\.,R$]+$/.test(text) && !item.descricao) {
                                        item.descricao = text.substring(0, 100);
                                    }

                                    // Quantidade (número pequeno)
                                    if (/^(\d{1,3}[,\.]?\d*)$/.test(text) && parseFloat(text.replace(',', '.')) < 1000) {
                                        var qty = parseFloat(text.replace(',', '.'));
                                        if (qty > 0 && qty < item.quantidade || item.quantidade === 1) {
                                            item.quantidade = qty;
                                        }
                                    }

                                    // Valores
                                    var value = extractValue(text);
                                    if (value > 0) {
                                        if (value > item.valorTotal) {
                                            item.valorTotal = value;
                                        }
                                        if (item.valorUnitario === 0 || value < item.valorTotal) {
                                            item.valorUnitario = value;
                                        }
                                    }
                                }

                                // Ajustar valores
                                if (item.valorUnitario === 0 && item.valorTotal > 0) {
                                    item.valorUnitario = item.valorTotal / item.quantidade;
                                }

                                if (item.descricao && item.valorTotal > 0) {
                                    items.push(item);
                                }
                            }
                        }
                    }
                }

                return JSON.stringify(items);
            })();
            ";
        }

        public string GenerateDetailedExtractionScript()
        {
            return @"
            (function() {
                var items = [];

                // Verificar se é portal de Santa Catarina
                var isSantaCatarina = window.location.href.includes('sat.sef.sc.gov.br') || 
                                     document.body.innerText.includes('SANTA CATARINA');

                if (isSantaCatarina) {
                    console.log('Portal Santa Catarina detectado, usando extração específica');
                    return extractFromSantaCatarina();
                }

                // Seletores específicos para diferentes SEFAZ
                var selectors = [
                    // Padrões comuns de tabelas de produtos
                    'table tbody tr:has(td:nth-child(1):contains(""1""))',
                    'table tr:has(td)',
                    '.produto, .item, .mercadoria',
                    '[class*=""produto""], [class*=""item""], [class*=""mercadoria""]'
                ];

                function extractFromSantaCatarina() {
                    var scItems = [];
                    
                    // Buscar por linhas de tabela que contenham produtos
                    var rows = document.querySelectorAll('table tr');
                    
                    for (var i = 0; i < rows.length; i++) {
                        var row = rows[i];
                        var cells = row.querySelectorAll('td');
                        
                        if (cells.length >= 6) { // Baseado na estrutura da imagem SC
                            var cellTexts = [];
                            for (var j = 0; j < cells.length; j++) {
                                var text = (cells[j].innerText || cells[j].textContent || '').trim();
                                cellTexts.push(text);
                            }
                            
                            // Verificar se é linha de produto
                            var hasDescription = cellTexts.some(text => text.length > 10 && !/^[\d\s\.,R$]+$/.test(text));
                            var hasValue = cellTexts.some(text => /\d+[,\.]\d{2}/.test(text));
                            
                            if (hasDescription && hasValue) {
                                var item = {
                                    codigo: (scItems.length + 1).toString().padStart(3, '0'),
                                    descricao: '',
                                    quantidade: 1,
                                    unidadeMedida: 'UN',
                                    valorUnitario: 0,
                                    valorTotal: 0,
                                    categoria: 'Santa Catarina'
                                };
                                
                                // Extrair dados baseado na estrutura SC
                                for (var k = 0; k < cellTexts.length; k++) {
                                    var text = cellTexts[k];
                                    
                                    // Descrição (texto longo)
                                    if (text.length > 10 && !/^[\d\s\.,R$]+$/.test(text) && !item.descricao) {
                                        item.descricao = text.substring(0, 120);
                                    }
                                    
                                    // Código (se contém 'Código:')
                                    var codigoMatch = text.match(/Código:\s*(\d+)/i);
                                    if (codigoMatch) {
                                        item.codigo = codigoMatch[1];
                                    }
                                    
                                    // Quantidade
                                    if (/^\d{1,3}[,\.]\d{1,3}$/.test(text)) {
                                        var qty = parseFloat(text.replace(',', '.'));
                                        if (qty > 0 && qty < 1000) {
                                            item.quantidade = qty;
                                        }
                                    }
                                    
                                    // Unidade
                                    if (/^[A-Z]{2,4}$/.test(text)) {
                                        item.unidadeMedida = text;
                                    }
                                    
                                    // Valores monetários
                                    var valueMatch = text.match(/(\d+[,\.]\d{2})/);
                                    if (valueMatch) {
                                        var value = parseFloat(valueMatch[1].replace(',', '.'));
                                        if (value > 0) {
                                            if (item.valorTotal === 0 || value > item.valorTotal) {
                                                if (item.valorTotal > 0) {
                                                    item.valorUnitario = item.valorTotal;
                                                }
                                                item.valorTotal = value;
                                            } else if (item.valorUnitario === 0) {
                                                item.valorUnitario = value;
                                            }
                                        }
                                    }
                                }
                                
                                // Ajustar valores
                                if (item.valorUnitario === 0 && item.valorTotal > 0) {
                                    item.valorUnitario = item.valorTotal / item.quantidade;
                                }
                                
                                if (item.descricao && item.valorTotal > 0) {
                                    scItems.push(item);
                                }
                            }
                        }
                    }
                    
                    console.log('Itens SC extraídos:', scItems.length);
                    return JSON.stringify(scItems);
                }

                function extractFromElements(elements) {
                    for (var i = 0; i < elements.length; i++) {
                        var element = elements[i];
                        var text = element.innerText || element.textContent || '';

                        // Pular cabeçalhos e elementos vazios
                        if (text.trim().length < 5 ||
                            /^(item|código|descrição|qtd|quantidade|valor|total|unidade)$/i.test(text.trim())) {
                            continue;
                        }

                        // Se é uma linha de tabela
                        if (element.tagName === 'TR') {
                            var cells = element.querySelectorAll('td');
                            if (cells.length >= 3) {
                                var item = extractFromTableRow(cells);
                                if (item) items.push(item);
                            }
                        } else {
                            // Se é um div/span de produto
                            var item = extractFromProductDiv(element);
                            if (item) items.push(item);
                        }
                    }
                }

                function extractFromTableRow(cells) {
                    var item = {
                        codigo: (items.length + 1).toString().padStart(3, '0'),
                        descricao: '',
                        quantidade: 1,
                        unidadeMedida: 'UN',
                        valorUnitario: 0,
                        valorTotal: 0,
                        categoria: 'WebView Detalhado'
                    };

                    var cellData = [];
                    for (var i = 0; i < cells.length; i++) {
                        var cellText = (cells[i].innerText || cells[i].textContent || '').trim();
                        cellData.push(cellText);
                    }

                    // Analisar cada célula
                    for (var i = 0; i < cellData.length; i++) {
                        var text = cellData[i];

                        // Código do produto (números no início)
                        if (/^\d{1,20}$/.test(text) && !item.codigo.match(/^\d{3}$/)) {
                            item.codigo = text;
                        }

                        // Descrição (texto longo sem números no início)
                        if (text.length > 15 && !/^[\d\s\.,R$]+$/.test(text) && !item.descricao) {
                            item.descricao = text.substring(0, 120);
                        }

                        // Quantidade
                        var qtyMatch = text.match(/^(\d{1,3}(?:[,\.]\d{1,3})?)$/);
                        if (qtyMatch) {
                            var qty = parseFloat(qtyMatch[1].replace(',', '.'));
                            if (qty > 0 && qty < 1000) {
                                item.quantidade = qty;
                            }
                        }

                        // Unidade
                        if (/^(UN|KG|LT|M|CM|PCT|CX|UN\.|KG\.|LT\.)$/i.test(text)) {
                            item.unidadeMedida = text.toUpperCase().replace('.', '');
                        }

                        // Valores monetários
                        var valueMatch = text.match(/R?\$?\s*(\d{1,10}[,\.]\d{2})/);
                        if (valueMatch) {
                            var value = parseFloat(valueMatch[1].replace(',', '.'));
                            if (value > 0) {
                                // Se ainda não tem valor total ou este é maior
                                if (item.valorTotal === 0 || value > item.valorTotal) {
                                    if (item.valorTotal > 0) {
                                        item.valorUnitario = item.valorTotal; // O anterior era unitário
                                    }
                                    item.valorTotal = value;
                                } else if (item.valorUnitario === 0 || value < item.valorTotal) {
                                    item.valorUnitario = value;
                                }
                            }
                        }
                    }

                    // Validações finais
                    if (item.valorUnitario === 0 && item.valorTotal > 0) {
                        item.valorUnitario = item.valorTotal / item.quantidade;
                    }

                    if (item.descricao && item.valorTotal > 0) {
                        return item;
                    }

                    return null;
                }

                function extractFromProductDiv(element) {
                    var text = element.innerText || element.textContent || '';

                    var item = {
                        codigo: (items.length + 1).toString().padStart(3, '0'),
                        descricao: '',
                        quantidade: 1,
                        unidadeMedida: 'UN',
                        valorUnitario: 0,
                        valorTotal: 0,
                        categoria: 'WebView Div'
                    };

                    // Extrair descrição (primeira linha ou texto mais longo)
                    var lines = text.split('\n').map(l => l.trim()).filter(l => l.length > 0);
                    if (lines.length > 0) {
                        var longestLine = lines.reduce((a, b) => a.length > b.length ? a : b);
                        if (longestLine.length > 10 && !/^[\d\s\.,R$]+$/.test(longestLine)) {
                            item.descricao = longestLine.substring(0, 100);
                        }
                    }

                    // Extrair valores
                    var valueMatches = text.match(/R?\$?\s*(\d{1,10}[,\.]\d{2})/g);
                    if (valueMatches) {
                        var values = valueMatches.map(v => parseFloat(v.replace(/[^0-9,\.]/g, '').replace(',', '.')));
                        values.sort((a, b) => b - a); // Maior primeiro

                        if (values.length > 0) {
                            item.valorTotal = values[0];
                            item.valorUnitario = values[values.length - 1]; // Menor valor (provavelmente unitário)
                        }
                    }

                    if (item.descricao && item.valorTotal > 0) {
                        return item;
                    }

                    return null;
                }

                // Executar extração com diferentes seletores
                for (var s = 0; s < selectors.length; s++) {
                    try {
                        var elements = document.querySelectorAll(selectors[s]);
                        if (elements.length > 0) {
                            extractFromElements(elements);
                            if (items.length > 0) break; // Parar no primeiro seletor que funcionar
                        }
                    } catch (e) {
                        console.log('Erro com seletor: ' + selectors[s], e);
                    }
                }

                return JSON.stringify(items);
            })();
            ";
        }

        private async Task<List<NFCeItem>> ParseExtractionResult(string result, string nfceId)
        {
            var items = new List<NFCeItem>();

            try
            {
                Debug.WriteLine($"[WebViewExtractionService] Parseando resultado: {result.Substring(0, Math.Min(200, result.Length))}...");

                var extractedData = JsonSerializer.Deserialize<JsonElement[]>(result);
                
                if (extractedData == null || extractedData.Length == 0) return items;

                foreach (var itemElement in extractedData)
                {
                    var itemDict = JsonSerializer.Deserialize<Dictionary<string, object>>(itemElement.GetRawText());
                    
                    if (itemDict == null) continue;

                    var item = new NFCeItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        NFCeId = nfceId,
                        Codigo = itemDict.TryGetValue("codigo", out var codigo) ? codigo?.ToString() ?? "001" : "001",
                        Descricao = itemDict.TryGetValue("descricao", out var desc) ? desc?.ToString() ?? "Produto extraído" : "Produto extraído",
                        Quantidade = itemDict.TryGetValue("quantidade", out var qty) ? Convert.ToDecimal(qty) : 1m,
                        UnidadeMedida = itemDict.TryGetValue("unidadeMedida", out var un) ? un?.ToString() ?? "UN" : "UN",
                        ValorUnitario = itemDict.TryGetValue("valorUnitario", out var vUnit) ? Convert.ToDecimal(vUnit) : 0m,
                        ValorTotal = itemDict.TryGetValue("valorTotal", out var vTotal) ? Convert.ToDecimal(vTotal) : 0m,
                        Categoria = itemDict.TryGetValue("categoria", out var cat) ? cat?.ToString() ?? "WebView" : "WebView"
                    };

                    // Validações
                    if (item.ValorUnitario == 0 && item.ValorTotal > 0)
                    {
                        item.ValorUnitario = item.ValorTotal / item.Quantidade;
                    }

                    if (item.Descricao.Length > 3 && item.ValorTotal > 0)
                    {
                        items.Add(item);
                        Debug.WriteLine($"[WebViewExtractionService] Item parseado: {item.Descricao} - Qtd: {item.Quantidade} - R$ {item.ValorTotal:F2}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WebViewExtractionService] Erro ao parsear resultado: {ex.Message}");
            }

            return items;
        }

        private async Task<NFCeItem?> CreateFallbackItem(WebView webView, string nfceId)
        {
            try
            {
                Debug.WriteLine("[WebViewExtractionService] Criando item fallback...");

                var script = @"
                (function() {
                    var pageText = document.body.innerText || document.body.textContent || '';

                    // Procurar valor total
                    var valorMatch = pageText.match(/(?:Total|TOTAL)[^0-9]*R?\$?\s*(\d{1,10}[,\.]\d{2})/i);
                    var valor = 0;
                    if (valorMatch) {
                        valor = parseFloat(valorMatch[1].replace(',', '.'));
                    }

                    // Procurar nome do estabelecimento
                    var nomeMatch = pageText.match(/(?:Razão Social|Emitente)[:\s]*([^\n\r]{10,80})/i);
                    var estabelecimento = nomeMatch ? nomeMatch[1].trim() : 'Estabelecimento';

                    return JSON.stringify({
                        valor: valor,
                        estabelecimento: estabelecimento
                    });
                })();
                ";

                var result = await webView.EvaluateJavaScriptAsync(script);

                if (!string.IsNullOrEmpty(result) && result != "null")
                {
                    var data = JsonSerializer.Deserialize<Dictionary<string, object>>(result);

                    var valor = data.TryGetValue("valor", out var v) ? Convert.ToDecimal(v) : 100m;
                    var estabelecimento = data.TryGetValue("estabelecimento", out var e) ? e?.ToString() ?? "Estabelecimento" : "Estabelecimento";

                    var item = new NFCeItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        NFCeId = nfceId,
                        Codigo = "001",
                        Descricao = $"Produto/Serviço - {estabelecimento}",
                        Quantidade = 1m,
                        UnidadeMedida = "UN",
                        ValorUnitario = valor,
                        ValorTotal = valor,
                        Categoria = "Fallback WebView"
                    };

                    Debug.WriteLine($"[WebViewExtractionService] Item fallback criado: R$ {valor:F2}");
                    return item;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[WebViewExtractionService] Erro ao criar item fallback: {ex.Message}");
            }

            return null;
        }
    }
}
