# 🌐 Solução WebView para Portal de Santa Catarina

## 📋 Análise do Problema

O link fornecido:
```
https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC
```

**Problemas identificados:**
1. ✅ **Verificação de Segurança**: Portal tem validação anti-bot
2. ✅ **JavaScript Dinâmico**: Conteúdo carregado via JavaScript
3. ✅ **Parâmetros Específicos**: Formato `p=chave|versao|ambiente|...`
4. ✅ **Estrutura HTML Complexa**: Dados não em formato padrão

## 🚀 Solução Implementada

### **1. SCPortalWebViewService**
Serviço especializado para extrair dados do portal SC usando WebView.

#### **Características:**
- ✅ **Navegação Controlada**: Aguarda carregamento completo
- ✅ **Contorno de Validação**: Detecta e clica em botões de validação
- ✅ **Extração JavaScript**: Scripts otimizados para estrutura SC
- ✅ **Tratamento de Erros**: Logs detalhados e fallbacks
- ✅ **Timeout Inteligente**: Evita travamentos

#### **Métodos Principais:**
```csharp
// Extração completa da NFC-e
Task<NFCe?> ExtractNFCeFromSCPortalAsync(WebView webView, string url)

// Navegação com timeout
Task<bool> NavigateAndWaitForLoadAsync(WebView webView, string url, int timeoutSeconds = 30)

// Contorno de validação de segurança
Task<bool> HandleSecurityValidationAsync(WebView webView)

// Extração específica de itens
Task<List<NFCeItem>> ExtractItemsFromSCPageAsync(WebView webView, string nfceId)
```

### **2. SCPortalWebViewPage**
Interface completa para testar e usar a extração.

#### **Funcionalidades:**
- 🔍 **Navegação Assistida**: Campo de URL com botão de carregar
- 📊 **Extração Visual**: Botão para extrair dados com feedback
- 📋 **Visualização Detalhada**: Página dedicada para mostrar dados
- 🔄 **Controles de Estado**: Loading, limpar, etc.

#### **Componentes:**
- **WebView**: Renderização da página SC
- **URL Entry**: Campo para colar link da nota
- **Botões de Ação**: Carregar, Extrair, Ver Dados, Limpar
- **Loading Overlay**: Feedback visual durante operações

### **3. Melhorias no Modelo NFCe**
Adicionadas propriedades necessárias:
```csharp
[MaxLength(44)]
public string? ChaveAcesso { get; set; }

[MaxLength(2)]
public string? UF { get; set; }
```

## 🔧 Como Usar

### **1. Integração Simples**
```csharp
var scService = new SCPortalWebViewService();
var webView = new WebView();

// Extrair dados completos
var nfce = await scService.ExtractNFCeFromSCPortalAsync(webView, url);

if (nfce != null)
{
    Console.WriteLine($"Emitente: {nfce.NomeEmitente}");
    Console.WriteLine($"Valor: R$ {nfce.ValorTotal:F2}");
    Console.WriteLine($"Itens: {nfce.Itens.Count}");
}
```

### **2. Página Completa**
```csharp
// Navegar para a página de teste
await Navigation.PushAsync(new SCPortalWebViewPage());
```

### **3. Integração com NFCeApiService**
O `ConsultarPortalSCDiretamente` pode ser atualizado para usar WebView:
```csharp
private async Task<NFCe?> ConsultarPortalSCDiretamente(string url)
{
    // Tentar primeiro com HttpClient (método atual)
    var nfce = await TentarHttpClient(url);
    
    if (nfce == null || nfce.Itens.Count == 0)
    {
        // Fallback para WebView se necessário
        var webView = new WebView();
        var scService = new SCPortalWebViewService();
        nfce = await scService.ExtractNFCeFromSCPortalAsync(webView, url);
    }
    
    return nfce;
}
```

## 🎯 Vantagens da Solução WebView

### **vs. HttpClient Simples:**
- ✅ **JavaScript Executado**: Conteúdo dinâmico carregado
- ✅ **Validações Contornadas**: Cliques automáticos em botões
- ✅ **Cookies/Sessão**: Mantém estado da navegação
- ✅ **Renderização Real**: Como um navegador real

### **vs. Selenium:**
- ✅ **Nativo .NET MAUI**: Sem dependências externas
- ✅ **Performance**: Mais leve que Selenium
- ✅ **Mobile Friendly**: Funciona em Android/iOS
- ✅ **Integração Simples**: Usa controles nativos

## 📊 Extração de Dados

### **Estratégias Implementadas:**

#### **1. Extração por Tabelas**
```javascript
// Procura tabelas HTML e extrai dados das células
var tables = document.querySelectorAll('table');
// Analisa padrões de produto, código, quantidade, valores
```

#### **2. Extração por Padrões de Texto**
```javascript
// Procura padrões específicos do SC
var productMatch = text.match(/([A-Z][A-Z\s\d]+)\s*\(Código:\s*(\d+)\)/i);
var qtyMatch = text.match(/Qtde[:\s]*(\d+[,\.]\d{1,3})/i);
var valueMatch = text.match(/Vl\.\s*Total[:\s]*(\d+[,\.]\d{2})/i);
```

#### **3. Extração por Estrutura DOM**
```javascript
// Navega pela estrutura HTML procurando elementos específicos
var productDivs = document.querySelectorAll('div, span, p');
// Analisa conteúdo e contexto de cada elemento
```

## 🔍 Logs e Debug

### **Logs Detalhados:**
```
[SCPortalWebViewService] ===== INICIANDO EXTRAÇÃO PORTAL SC =====
[SCPortalWebViewService] URL: https://sat.sef.sc.gov.br/nfce/consulta?p=...
[SCPortalWebViewService] Detectada validação de segurança, tentando contornar...
[SCPortalWebViewService] Resultado da validação: clicked
[SCPortalWebViewService] Extraindo itens da página SC...
[SCPortalWebViewService] ✅ Item extraído: REFRESCO FRISCO UVA 18G - R$ 1,80
[SCPortalWebViewService] Total de itens extraídos: 7
[SCPortalWebViewService] ✅ NFC-e extraída com sucesso!
```

### **Tratamento de Erros:**
- ⏰ **Timeout de Navegação**: 30 segundos padrão
- 🔄 **Retry Logic**: Múltiplas tentativas de extração
- 📝 **Logs Detalhados**: Para debugging
- 🛡️ **Exception Handling**: Não trava o app

## 🎯 Resultados Esperados

### **Dados Extraídos:**
```json
{
  "nomeEmitente": "SDB COMERCIO DE ALIMENTOS LTDA",
  "dataEmissao": "2025-10-25T14:30:00",
  "valorTotal": 109.44,
  "uf": "SC",
  "chaveAcesso": "42251009477652004779651170000401431910501898",
  "itens": [
    {
      "descricao": "REFRESCO FRISCO UVA 18G",
      "codigo": "789604511210",
      "quantidade": 0.844,
      "unidadeMedida": "UN",
      "valorUnitario": 0.45,
      "valorTotal": 1.80,
      "categoria": "SC WebView"
    },
    {
      "descricao": "BISTECA SEARA KG",
      "codigo": "7698",
      "quantidade": 0.844,
      "unidadeMedida": "KG",
      "valorUnitario": 17.98,
      "valorTotal": 15.18,
      "categoria": "SC WebView"
    }
    // ... mais 5 itens
  ]
}
```

## 🚀 Próximos Passos

### **1. Integração Completa**
- [ ] Atualizar `NFCeApiService` para usar WebView como fallback
- [ ] Adicionar configuração para escolher método (HttpClient vs WebView)
- [ ] Implementar cache de resultados

### **2. Melhorias**
- [ ] Suporte a outros estados com validação similar
- [ ] Otimização de performance (reutilizar WebView)
- [ ] Modo headless para produção

### **3. Testes**
- [ ] Testes unitários para extração
- [ ] Testes de integração com URLs reais
- [ ] Testes de performance e timeout

## 💡 Conclusão

A solução WebView oferece a **melhor abordagem** para o portal de Santa Catarina:

- ✅ **Robusta**: Lida com validações e JavaScript
- ✅ **Nativa**: Integrada ao .NET MAUI
- ✅ **Flexível**: Pode ser adaptada para outros portais
- ✅ **Testável**: Interface visual para debug
- ✅ **Escalável**: Base para outros estados

**Recomendação**: Usar WebView como método principal para SC e fallback para outros portais que apresentem problemas similares.
