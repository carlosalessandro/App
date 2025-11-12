using App.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Xml.Linq;

namespace App.Services
{
    /// <summary>
    /// Serviço para consulta de NFC-e via API da SEFAZ
    /// </summary>
    public class NFCeApiService : INFCeApiService
    {
        private readonly HttpClient _httpClient;
        private readonly ConfigService _configService;
        private readonly Dictionary<string, string> _urlsPorEstado;

        public NFCeApiService(ConfigService configService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(_configService.GetIntPreference("NFCe", "TimeoutSeconds", 30))
            };

            // Configurar User-Agent para evitar bloqueios
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

            // Mapeamento de URLs por estado
            _urlsPorEstado = new Dictionary<string, string>
            {
                { "11", "https://www.nfce.sefin.ro.gov.br" }, // RO
                { "12", "https://sistemas.sefaz.ac.gov.br/nfce/qrcode" }, // AC
                { "13", "https://sistemas.sefaz.am.gov.br/nfceweb/consultarNFCe.jsp" }, // AM
                { "14", "https://www.sefaz.rr.gov.br/nfce/servlet/wp_consulta_nfce" }, // RR
                { "15", "https://appnfc.sefa.pa.gov.br/portal/view/consultas/nfce/consultanfce.seam" }, // PA
                { "16", "https://www.sefaz.ap.gov.br/nfce/qrcode" }, // AP
                { "17", "https://www.sefaz.to.gov.br/nfce/qrcode" }, // TO
                { "21", "https://www.nfce.sefaz.ma.gov.br/portal/consultarNFCe.jsp" }, // MA
                { "22", "https://webas.sefaz.pi.gov.br/nfceweb/consultarNFCe.jsf" }, // PI
                { "23", "https://nfce.sefaz.ce.gov.br/pages/consultaNota.jsf" }, // CE
                { "24", "https://nfce.set.rn.gov.br/consultarNFCe.aspx" }, // RN
                { "25", "https://www.receita.pb.gov.br/nfce/consulta" }, // PB
                { "26", "https://nfce.sefaz.pe.gov.br/nfce-web/consultarNFCe" }, // PE
                { "27", "https://nfce.sefaz.al.gov.br/QRCode" }, // AL
                { "28", "https://www.nfce.se.gov.br/portal/consultarNFCe.jsp" }, // SE
                { "29", "https://nfe.sefaz.ba.gov.br/servicos/nfce/qrcode.aspx" }, // BA
                { "31", "https://nfce.fazenda.mg.gov.br/portalnfce" }, // MG
                { "32", "https://app.sefaz.es.gov.br/ConsultaNFCe" }, // ES
                { "33", "https://nfce.fazenda.rj.gov.br/consulta" }, // RJ
                { "35", "https://www.nfce.fazenda.sp.gov.br/NFCeConsultaPublica/Consulta.aspx" }, // SP
                { "41", "https://www.fazenda.pr.gov.br/nfce/qrcode" }, // PR
                { "42", "https://sat.sef.sc.gov.br/nfce/consulta" }, // SC
                { "43", "https://www.sefaz.rs.gov.br/NFCE/NFCE-COM.aspx" }, // RS
                { "50", "https://www.dfe.ms.gov.br/nfce/qrcode" }, // MS
                { "51", "https://www.sefaz.mt.gov.br/nfce/consultanfce" }, // MT
                { "52", "https://nfe.go.gov.br/nfeweb/sites/nfce/danfeNFCe" }, // GO
                { "53", "https://dec.fazenda.df.gov.br/ConsultarNFCe.aspx" }  // DF
            };
        }

        public async Task<NFCe?> ConsultarNFCePorChaveAsync(string chaveAcesso)
        {
            if (string.IsNullOrWhiteSpace(chaveAcesso))
            {
                System.Diagnostics.Debug.WriteLine("Chave de acesso vazia");
                return null;
            }

            // Limpar a chave (remover espaços e caracteres especiais)
            chaveAcesso = new string(chaveAcesso.Where(char.IsDigit).ToArray());

            if (!ValidarChaveAcesso(chaveAcesso))
            {
                System.Diagnostics.Debug.WriteLine($"Chave de acesso inválida: {chaveAcesso}");
                return null;
            }

            try
            {
                var uf = IdentificarUF(chaveAcesso);
                if (string.IsNullOrEmpty(uf))
                {
                    System.Diagnostics.Debug.WriteLine($"Não foi possível identificar UF da chave: {chaveAcesso}");
                    return null;
                }

                var urlBase = ObterUrlSEFAZ(uf);

                // Montar URL de acordo com o estado
                string url;
                if (uf == "42") // Santa Catarina usa formato especial
                {
                    url = $"{urlBase}?p={chaveAcesso}";
                }
                else
                {
                    url = $"{urlBase}?chNFe={chaveAcesso}";
                }

                System.Diagnostics.Debug.WriteLine($"Consultando NFC-e na URL: {url}");

                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro HTTP: {response.StatusCode}");
                    return null;
                }

                var html = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Resposta recebida, tamanho: {html.Length} caracteres");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Primeiros 200 caracteres: {html.Substring(0, Math.Min(200, html.Length))}...");

                // Tentar parsear o HTML para extrair dados
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tentando parsear HTML...");
                var nfce = ParsearHtmlNFCe(html, chaveAcesso);

                if (nfce == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ⚠️ Parser HTML falhou, tentando baixar XML...");
                    // Tentar baixar XML diretamente
                    var xml = await BaixarXMLAsync(chaveAcesso);
                    if (!string.IsNullOrEmpty(xml))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] XML baixado, tamanho: {xml.Length} caracteres");
                        nfce = ParsearXmlNFCe(xml, chaveAcesso);
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Não foi possível baixar XML");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ NFC-e parseada do HTML com sucesso!");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Emitente: {nfce.NomeEmitente}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor: R$ {nfce.ValorTotal:F2}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Itens: {nfce.Itens?.Count ?? 0}");
                }

                return nfce;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao consultar NFC-e: {ex.Message}");
                return null;
            }
        }

        public async Task<NFCe?> ConsultarNFCePorQRCodeAsync(string qrCodeUrl)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== CONSULTANDO QR CODE =====");
            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] URL recebida: {qrCodeUrl}");

            // Se a URL já é do portal SC, usar diretamente
            if (qrCodeUrl.Contains("sat.sef.sc.gov.br"))
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] URL do portal SC detectada, consultando diretamente");
                return await ConsultarPortalSCDiretamente(qrCodeUrl);
            }

            var chaveAcesso = ExtrairChaveAcesso(qrCodeUrl);

            if (string.IsNullOrEmpty(chaveAcesso))
            {
                System.Diagnostics.Debug.WriteLine($"Não foi possível extrair chave de acesso do QR Code: {qrCodeUrl}");
                return null;
            }

            return await ConsultarNFCePorChaveAsync(chaveAcesso);
        }

        public string? ExtrairChaveAcesso(string qrCodeContent)
        {
            if (string.IsNullOrWhiteSpace(qrCodeContent))
                return null;

            // Padrão 1: Chave de 44 dígitos direta
            var matchChave = Regex.Match(qrCodeContent, @"\b\d{44}\b");
            if (matchChave.Success)
            {
                return matchChave.Value;
            }

            // Padrão 2: URL com parâmetro chNFe
            var matchUrl = Regex.Match(qrCodeContent, @"chNFe=(\d{44})", RegexOptions.IgnoreCase);
            if (matchUrl.Success)
            {
                return matchUrl.Groups[1].Value;
            }

            // Padrão 3: URL com parâmetro p (formato compacto usado por algumas SEFAZ)
            // Formato: p=chave44digitos|versao|tpAmb|dhEmi|vNF|digVal|idToken|cHashQRCode
            // Exemplo SC: p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC
            var matchP = Regex.Match(qrCodeContent, @"[?&]p=([^&]+)");
            if (matchP.Success)
            {
                var parametroP = matchP.Groups[1].Value;
                var partes = parametroP.Split('|');

                // A primeira parte é sempre a chave de acesso (44 dígitos)
                if (partes.Length > 0)
                {
                    var possivelChave = partes[0];
                    if (possivelChave.Length == 44 && possivelChave.All(char.IsDigit))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Chave extraída do parâmetro p: {possivelChave}");
                        return possivelChave;
                    }
                }

                // Formato alternativo (alguns estados): UF|versao|tpAmb|numero|CNPJ|chave|...
                if (partes.Length >= 6)
                {
                    var possivelChave = partes[5];
                    if (possivelChave.Length == 44 && possivelChave.All(char.IsDigit))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Chave extraída do formato alternativo: {possivelChave}");
                        return possivelChave;
                    }
                }
            }

            // Padrão 4: URL com parâmetro rq (usado pelo portal SC)
            // Exemplo: rq=t8BOzGQxqyHLPyogkIg1M0dMhrdpG%2FEbSNKzBtnJ49FUs52gHgey062mSKQYQqgV3eY2boeQKk8YxqC3u3waupUXQDNqdlwkNmKCe%2BzUAVHbe3bHgkaGaSl0pxXHxbS%2BPaZ8spGGCIwxLWvJfe%2BZyq9ena26%2B3iK
            var matchRq = Regex.Match(qrCodeContent, @"[?&]rq=([^&]+)");
            if (matchRq.Success)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Parâmetro rq encontrado no portal SC: {matchRq.Groups[1].Value}");
                // Para URLs com rq, não temos chave de acesso direta, usar a URL completa como ID
                return System.Web.HttpUtility.UrlDecode(matchRq.Groups[1].Value);
            }

            // Padrão 4: Extrair qualquer sequência de 44 dígitos
            var todosNumeros = new string(qrCodeContent.Where(char.IsDigit).ToArray());
            if (todosNumeros.Length >= 44)
            {
                return todosNumeros.Substring(0, 44);
            }

            return null;
        }

        public async Task<string?> BaixarXMLAsync(string chaveAcesso)
        {
            if (!ValidarChaveAcesso(chaveAcesso))
                return null;

            try
            {
                var uf = IdentificarUF(chaveAcesso);
                if (string.IsNullOrEmpty(uf))
                    return null;

                var urlBase = ObterUrlSEFAZ(uf);

                // Algumas SEFAZ disponibilizam download direto do XML
                var urlXml = $"{urlBase}/download?chNFe={chaveAcesso}";

                var response = await _httpClient.GetAsync(urlXml);

                if (response.IsSuccessStatusCode)
                {
                    var xml = await response.Content.ReadAsStringAsync();

                    // Verificar se é XML válido
                    if (xml.Contains("<?xml") || xml.Contains("<nfeProc") || xml.Contains("<NFe"))
                    {
                        return xml;
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao baixar XML: {ex.Message}");
                return null;
            }
        }

        public bool ValidarChaveAcesso(string chaveAcesso)
        {
            if (string.IsNullOrWhiteSpace(chaveAcesso))
                return false;

            // Remover espaços e caracteres não numéricos
            chaveAcesso = new string(chaveAcesso.Where(char.IsDigit).ToArray());

            // Deve ter exatamente 44 dígitos
            if (chaveAcesso.Length != 44)
                return false;

            // Validar dígito verificador (último dígito)
            try
            {
                var chave43 = chaveAcesso.Substring(0, 43);
                var digitoVerificador = int.Parse(chaveAcesso.Substring(43, 1));

                var calculado = CalcularDigitoVerificador(chave43);

                return calculado == digitoVerificador;
            }
            catch
            {
                return false;
            }
        }

        public string? IdentificarUF(string chaveAcesso)
        {
            if (string.IsNullOrWhiteSpace(chaveAcesso) || chaveAcesso.Length < 2)
                return null;

            // Limpar a chave
            chaveAcesso = new string(chaveAcesso.Where(char.IsDigit).ToArray());

            if (chaveAcesso.Length < 2)
                return null;

            // Os dois primeiros dígitos representam o código da UF
            return chaveAcesso.Substring(0, 2);
        }

        public string ObterUrlSEFAZ(string uf)
        {
            if (_urlsPorEstado.TryGetValue(uf, out var url))
            {
                return url;
            }

            // Retornar URL padrão (SP)
            return _configService.GetFromPreferences("NFCe", "ApiUrlDefault",
                "https://www.nfce.fazenda.sp.gov.br/NFCeConsultaPublica/Consulta.aspx");
        }

        public async Task<bool> TestarConexaoAsync()
        {
            try
            {
                var urlTeste = _configService.GetFromPreferences("NFCe", "ApiUrlDefault",
                    "https://www.nfce.fazenda.sp.gov.br/NFCeConsultaPublica/Consulta.aspx");

                var response = await _httpClient.GetAsync(urlTeste);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        #region Métodos Privados de Parsing

        private NFCe? ParsearHtmlNFCe(string html, string chaveAcesso)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Parseando HTML da NFC-e...");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tamanho do HTML: {html.Length} caracteres");

                // Tentar múltiplos padrões de extração
                var nfce = new NFCe
                {
                    Id = !string.IsNullOrEmpty(chaveAcesso) ? chaveAcesso : Guid.NewGuid().ToString(),
                    CNPJ = ExtrairCNPJHtml(html),
                    NomeEmitente = ExtrairEmitenteHtml(html),
                    Estabelecimento = ExtrairEstabelecimentoHtml(html),
                    DataEmissao = ExtrairDataEmissaoHtml(html),
                    ValorTotal = ExtrairValorTotalHtml(html)
                };

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Dados extraídos do HTML:");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   CNPJ: {nfce.CNPJ}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Emitente: {nfce.NomeEmitente}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Estabelecimento: {nfce.Estabelecimento}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor: R$ {nfce.ValorTotal:F2}");

                if (string.IsNullOrEmpty(nfce.CNPJ))
                    nfce.CNPJ = "00.000.000/0000-00";

                if (string.IsNullOrEmpty(nfce.NomeEmitente))
                    nfce.NomeEmitente = "Estabelecimento";

                if (string.IsNullOrEmpty(nfce.Estabelecimento))
                    nfce.Estabelecimento = nfce.NomeEmitente;

                nfce.Itens = ExtrairItensHtml(html, nfce.Id);

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Itens extraídos: {nfce.Itens?.Count ?? 0}");
                if (nfce.Itens != null && nfce.Itens.Any())
                {
                    foreach (var item in nfce.Itens)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   - {item.Descricao} | Qtd: {item.Quantidade} | R$ {item.ValorTotal:F2}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ⚠️ AVISO: Nenhum item foi extraído do HTML!");
                }

                return nfce;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro ao parsear HTML: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        private string ExtrairCNPJHtml(string html)
        {
            // Padrões para CNPJ
            var padroes = new[]
            {
                @"CNPJ[:\s]*(\d{2}\.\d{3}\.\d{3}/\d{4}-\d{2})",
                @"CNPJ[:\s]*(\d{14})",
                @"<.*?>CNPJ.*?(\d{2}\.\d{3}\.\d{3}/\d{4}-\d{2})",
                @"CPF/CNPJ[:\s]*(\d{2}\.\d{3}\.\d{3}/\d{4}-\d{2})",
                @"Emitente.*?(\d{2}\.\d{3}\.\d{3}/\d{4}-\d{2})"
            };

            foreach (var padrao in padroes)
            {
                var match = Regex.Match(html, padrao, RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (match.Success)
                {
                    var cnpj = match.Groups[1].Value;
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] CNPJ extraído com padrão: {padrao}");
                    return FormatarCNPJ(cnpj);
                }
            }

            return string.Empty;
        }

        private string ExtrairEmitenteHtml(string html)
        {
            // Padrões para Nome do Emitente
            var padroes = new[]
            {
                @"(?:Razão Social|Nome Empresarial|Emitente)[:\s]*([^\n<>]+?)(?:<|$|\n)",
                @"<.*?class=[""']?emitente[""']?.*?>([^<]+)",
                @"Nome[:\s]*([A-Z][^\n<]{5,100})",
                @"Estabelecimento[:\s]*([A-Z][^\n<]{5,100})"
            };

            foreach (var padrao in padroes)
            {
                var match = Regex.Match(html, padrao, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var nome = match.Groups[1].Value.Trim();
                    if (nome.Length > 3 && !nome.Contains("CNPJ") && !nome.Contains("CPF"))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Emitente extraído: {nome}");
                        return nome;
                    }
                }
            }

            return string.Empty;
        }

        private string ExtrairEstabelecimentoHtml(string html)
        {
            // Padrões para Nome Fantasia/Estabelecimento
            var padroes = new[]
            {
                @"(?:Nome Fantasia|Fantasia)[:\s]*([^\n<>]+?)(?:<|$|\n)",
                @"Estabelecimento[:\s]*([A-Z][^\n<]{3,100})"
            };

            foreach (var padrao in padroes)
            {
                var match = Regex.Match(html, padrao, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var nome = match.Groups[1].Value.Trim();
                    if (nome.Length > 3)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Estabelecimento extraído: {nome}");
                        return nome;
                    }
                }
            }

            return string.Empty;
        }

        private DateTime ExtrairDataEmissaoHtml(string html)
        {
            // Padrões para data de emissão
            var padroes = new[]
            {
                @"(?:Data.*?Emissão|Emitida em)[:\s]*(\d{2}/\d{2}/\d{4})",
                @"(\d{2}/\d{2}/\d{4})\s+(\d{2}:\d{2}:\d{2})",
                @"dhEmi[:\s]*(\d{2}/\d{2}/\d{4})"
            };

            foreach (var padrao in padroes)
            {
                var match = Regex.Match(html, padrao, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var dataStr = match.Groups[1].Value;
                    if (DateTime.TryParse(dataStr, out var data))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Data extraída: {data:dd/MM/yyyy HH:mm}");
                        return data;
                    }
                }
            }

            return DateTime.Now;
        }

        private decimal ExtrairValorTotalHtml(string html)
        {
            // Padrões para valor total
            var padroes = new[]
            {
                @"(?:Valor Total|Total da Nota|vNF)[:\s]*R?\$?\s*(\d{1,6}[,\.]\d{2})",
                @"(?:Valor.*?Pagar|Total)[:\s]*R?\$?\s*(\d{1,6}[,\.]\d{2})",
                @"<.*?total.*?>.*?R?\$?\s*(\d{1,6}[,\.]\d{2})"
            };

            foreach (var padrao in padroes)
            {
                var match = Regex.Match(html, padrao, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var valorStr = match.Groups[1].Value;
                    valorStr = valorStr.Replace(".", "").Replace(",", ".");

                    if (decimal.TryParse(valorStr,
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var valor))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Valor extraído: R$ {valor:F2}");
                        return valor;
                    }
                }
            }

            return 0;
        }

        private string FormatarCNPJ(string cnpj)
        {
            // Remove todos os caracteres não numéricos
            cnpj = new string(cnpj.Where(char.IsDigit).ToArray());

            if (cnpj.Length != 14)
                return cnpj;

            // Formata: 00.000.000/0000-00
            return $"{cnpj.Substring(0, 2)}.{cnpj.Substring(2, 3)}.{cnpj.Substring(5, 3)}/{cnpj.Substring(8, 4)}-{cnpj.Substring(12, 2)}";
        }

        private NFCe? ParsearXmlNFCe(string xml, string chaveAcesso)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Parseando XML da NFC-e...");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tamanho do XML: {xml.Length} caracteres");

                var doc = XDocument.Parse(xml);
                XNamespace ns = "http://www.portalfiscal.inf.br/nfe";

                var infNFe = doc.Descendants(ns + "infNFe").FirstOrDefault();
                if (infNFe == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Elemento infNFe não encontrado no XML");
                    return null;
                }

                var emit = infNFe.Descendants(ns + "emit").FirstOrDefault();
                var total = infNFe.Descendants(ns + "total").FirstOrDefault();
                var ide = infNFe.Descendants(ns + "ide").FirstOrDefault();

                var nfce = new NFCe
                {
                    Id = !string.IsNullOrEmpty(chaveAcesso) ? chaveAcesso : Guid.NewGuid().ToString(),
                    CNPJ = emit?.Element(ns + "CNPJ")?.Value ?? "00.000.000/0000-00",
                    NomeEmitente = emit?.Element(ns + "xNome")?.Value ?? "Estabelecimento",
                    Estabelecimento = emit?.Element(ns + "xFant")?.Value ?? emit?.Element(ns + "xNome")?.Value ?? "Estabelecimento",
                    DataEmissao = DateTime.TryParse(ide?.Element(ns + "dhEmi")?.Value, out var data) ? data : DateTime.Now,
                    ValorTotal = decimal.TryParse(total?.Element(ns + "ICMSTot")?.Element(ns + "vNF")?.Value?.Replace(".", ","), out var valor) ? valor : 0
                };

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Dados extraídos do XML:");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   CNPJ: {nfce.CNPJ}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Emitente: {nfce.NomeEmitente}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor: R$ {nfce.ValorTotal:F2}");

                // Extrair itens
                var dets = infNFe.Descendants(ns + "det");
                nfce.Itens = new List<NFCeItem>();

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Encontrados {dets.Count()} elementos 'det' no XML");

                int itemCount = 0;
                foreach (var det in dets)
                {
                    var prod = det.Element(ns + "prod");
                    if (prod != null)
                    {
                        itemCount++;
                        var item = new NFCeItem
                        {
                            Id = Guid.NewGuid().ToString(),
                            NFCeId = nfce.Id,
                            Codigo = prod.Element(ns + "cProd")?.Value ?? "",
                            Descricao = prod.Element(ns + "xProd")?.Value ?? "",
                            Quantidade = decimal.TryParse(prod.Element(ns + "qCom")?.Value?.Replace(".", ","), out var qtd) ? qtd : 0,
                            UnidadeMedida = prod.Element(ns + "uCom")?.Value ?? "UN",
                            ValorUnitario = decimal.TryParse(prod.Element(ns + "vUnCom")?.Value?.Replace(".", ","), out var vUnit) ? vUnit : 0,
                            ValorTotal = decimal.TryParse(prod.Element(ns + "vProd")?.Value?.Replace(".", ","), out var vProd) ? vProd : 0
                        };

                        nfce.Itens.Add(item);
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Item {itemCount} do XML: {item.Descricao} - Qtd: {item.Quantidade} - R$ {item.ValorTotal:F2}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Total de {nfce.Itens.Count} itens extraídos do XML");

                return nfce;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Erro ao parsear XML: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        private string ExtrairCampoHtml(string html, string pattern)
        {
            var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
        }

        private decimal ExtrairValorHtml(string html, string pattern)
        {
            var valorStr = ExtrairCampoHtml(html, pattern);

            if (string.IsNullOrEmpty(valorStr))
                return 0;

            // Limpar e converter
            valorStr = valorStr.Replace("R$", "").Replace(" ", "").Trim();

            if (decimal.TryParse(valorStr.Replace(".", "").Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out var valor))
            {
                return valor;
            }

            return 0;
        }

        private List<NFCeItem> ExtrairItensHtml(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== INICIANDO EXTRAÇÃO DE ITENS =====");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tamanho HTML: {html.Length} caracteres");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] NFCeId: {nfceId}");

                // Primeiro tentar extração específica para Santa Catarina
                var itensSC = ExtrairItensSantaCatarina(html, nfceId);
                if (itensSC != null && itensSC.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Extração SC bem-sucedida: {itensSC.Count} itens");
                    return itensSC;
                }

                // Fallback para método genérico
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tentando método genérico...");

                // Remover quebras de linha e espaços extras para facilitar parsing
                var htmlLimpo = Regex.Replace(html, @"\s+", " ");

                // Método 1: Buscar por todas as linhas TR da tabela de produtos
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tentando extrair de linhas TR...");

                var linhasProdutos = Regex.Matches(htmlLimpo, @"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase);
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Encontradas {linhasProdutos.Count} linhas TR no HTML");

                int itemNumero = 0;
                foreach (Match linha in linhasProdutos)
                {
                    var linhaHtml = linha.Groups[1].Value;

                    // Extrair todas as células TD
                    var celulas = Regex.Matches(linhaHtml, @"<td[^>]*>(.*?)</td>", RegexOptions.IgnoreCase);

                    if (celulas.Count < 3) continue;

                    var dadosCelulas = new List<string>();
                    foreach (Match celula in celulas)
                    {
                        var conteudo = celula.Groups[1].Value;
                        // Remover tags HTML
                        conteudo = Regex.Replace(conteudo, @"<[^>]+>", "");
                        // Decodificar entidades HTML
                        conteudo = System.Net.WebUtility.HtmlDecode(conteudo);
                        conteudo = conteudo.Trim();
                        dadosCelulas.Add(conteudo);
                    }

                    // Pular linhas de cabeçalho
                    if (dadosCelulas.Any(c => c.ToLower().Contains("código") ||
                                             c.ToLower().Contains("descrição") ||
                                             c.ToLower().Contains("produto") ||
                                             c.ToLower().Contains("qtd")))
                        continue;

                    // Verificar se é uma linha válida de produto (deve ter valores numéricos)
                    bool temValorMonetario = dadosCelulas.Any(c => Regex.IsMatch(c, @"\d+[,\.]\d{2}"));
                    if (!temValorMonetario) continue;

                    // Extrair dados do produto
                    string codigo = "";
                    string descricao = "";
                    decimal quantidade = 0;
                    string unidade = "UN";
                    decimal valorUnitario = 0;
                    decimal valorTotal = 0;

                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] --- Analisando linha com {dadosCelulas.Count} células ---");

                    for (int i = 0; i < dadosCelulas.Count; i++)
                    {
                        var celula = dadosCelulas[i];
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Célula {i}: '{celula}'");

                        // Código (primeira célula com número/texto curto)
                        if (string.IsNullOrEmpty(codigo) && !string.IsNullOrEmpty(celula) && celula.Length <= 30)
                        {
                            codigo = celula;
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como CÓDIGO");
                            continue;
                        }

                        // Descrição (texto longo, não apenas números)
                        if (string.IsNullOrEmpty(descricao) && celula.Length > 3 &&
                            !Regex.IsMatch(celula, @"^[\d\s,\.]+$") &&
                            !Regex.IsMatch(celula, @"^(UN|KG|LT|PC|CX|MT)$", RegexOptions.IgnoreCase))
                        {
                            descricao = celula;
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como DESCRIÇÃO");
                            continue;
                        }

                        // Quantidade (número com vírgula, até 3 casas decimais, menor que 10000)
                        if (quantidade == 0 && Regex.IsMatch(celula, @"^\d{1,5}[,\.]\d{1,3}$"))
                        {
                            var numStr = celula.Replace(".", "").Replace(",", ".");
                            if (decimal.TryParse(numStr, System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out var qtd) && qtd < 10000)
                            {
                                quantidade = qtd;
                                System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como QUANTIDADE: {quantidade}");
                                continue;
                            }
                        }

                        // Unidade (texto curto de 2-4 letras, sem números)
                        if (unidade == "UN" && celula.Length >= 2 && celula.Length <= 4 &&
                            Regex.IsMatch(celula, @"^[A-Z]{2,4}$", RegexOptions.IgnoreCase))
                        {
                            unidade = celula.ToUpper();
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como UNIDADE: {unidade}");
                            continue;
                        }

                        // Valores monetários (XX,XX ou X.XXX,XX)
                        if (Regex.IsMatch(celula, @"\d+[,\.]\d{2}$"))
                        {
                            var valorStr = celula.Replace(".", "").Replace(",", ".");
                            if (decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out var valor))
                            {
                                if (valorUnitario == 0)
                                {
                                    valorUnitario = valor;
                                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como VALOR UNITÁRIO: {valorUnitario:F2}");
                                }
                                else if (valorTotal == 0)
                                {
                                    valorTotal = valor;
                                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   -> Identificado como VALOR TOTAL: {valorTotal:F2}");
                                }
                            }
                        }
                    }

                    // Validações e cálculos
                    if (string.IsNullOrEmpty(descricao) || descricao == codigo)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   ⚠️ Descrição inválida, pulando linha");
                        continue;
                    }

                    if (quantidade == 0) quantidade = 1;

                    // Calcular valores faltantes
                    if (valorTotal > 0 && valorUnitario == 0 && quantidade > 0)
                        valorUnitario = valorTotal / quantidade;
                    else if (valorUnitario > 0 && valorTotal == 0)
                        valorTotal = valorUnitario * quantidade;

                    if (valorTotal == 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   ⚠️ Valor total zerado, pulando linha");
                        continue;
                    }

                    itemNumero++;
                    var item = new NFCeItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        NFCeId = nfceId,
                        Codigo = string.IsNullOrEmpty(codigo) ? $"{itemNumero:000}" : codigo,
                        Descricao = descricao.Length > 150 ? descricao.Substring(0, 150) : descricao,
                        Quantidade = quantidade,
                        UnidadeMedida = unidade,
                        ValorUnitario = Math.Round(valorUnitario, 2),
                        ValorTotal = Math.Round(valorTotal, 2),
                        Categoria = "Diversos"
                    };

                    itens.Add(item);

                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ ITEM {itemNumero} EXTRAÍDO:");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    Código: {item.Codigo}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    Descrição: {item.Descricao}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    Qtde: {item.Quantidade:N3}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    UN: {item.UnidadeMedida}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    Vl.Unit: R$ {item.ValorUnitario:N2}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]    Vl.Total: R$ {item.ValorTotal:N2}");
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== EXTRAÇÃO CONCLUÍDA =====");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Total de itens extraídos: {itens.Count}");

                // Fallback apenas se realmente não encontrou nada
                if (itens.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ⚠️ Nenhum item extraído, criando fallback...");
                    var valorTotalNFCe = ExtrairValorTotalHtml(html);

                    var itemGenerico = new NFCeItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        NFCeId = nfceId,
                        Codigo = "001",
                        Descricao = "Produto/Serviço (Use WebView para ver detalhes completos)",
                        Quantidade = 1,
                        UnidadeMedida = "UN",
                        ValorUnitario = valorTotalNFCe,
                        ValorTotal = valorTotalNFCe,
                        Categoria = "Diversos"
                    };

                    itens.Add(itemGenerico);
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Item genérico criado com valor R$ {valorTotalNFCe:F2}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ ERRO CRÍTICO ao extrair itens: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
            }

            return itens;
        }

        private List<NFCeItem> TentarExtrairDeTabelaEstruturadaOLD(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                // Procurar por tabelas que contenham produtos
                var tabelasMatch = Regex.Matches(html, @"<table[^>]*>(.*?)</table>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                foreach (Match tabela in tabelasMatch)
                {
                    var tabelaHtml = tabela.Groups[1].Value;

                    // Extrair linhas da tabela
                    var linhasMatch = Regex.Matches(tabelaHtml, @"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                    foreach (Match linha in linhasMatch)
                    {
                        var linhaHtml = linha.Groups[1].Value;

                        // Extrair células
                        var celulasMatch = Regex.Matches(linhaHtml, @"<t[dh][^>]*>(.*?)</t[dh]>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                        if (celulasMatch.Count < 3)
                            continue;

                        var celulas = new List<string>();
                        foreach (Match celula in celulasMatch)
                        {
                            var texto = Regex.Replace(celula.Groups[1].Value, @"<[^>]+>", " ");
                            texto = Regex.Replace(texto, @"\s+", " ").Trim();
                            celulas.Add(texto);
                        }

                        // Verificar se é uma linha de cabeçalho (skip)
                        if (celulas.Any(c => c.ToLower().Contains("descrição") || c.ToLower().Contains("produto") || c.ToLower().Contains("qtd")))
                            continue;

                        // Verificar se tem valores numéricos (indicando que é um item)
                        bool temValor = celulas.Any(c => Regex.IsMatch(c, @"\d+[,\.]\d{2}"));
                        if (!temValor)
                            continue;

                        // Tentar identificar as colunas
                        string codigo = "";
                        string descricao = "";
                        decimal quantidade = 0;
                        string unidade = "UN";
                        decimal valorUnitario = 0;
                        decimal valorTotal = 0;

                        // Padrão comum: [Código] [Descrição] [Qtd] [UN] [Vl.Unit] [Vl.Total]
                        for (int i = 0; i < celulas.Count; i++)
                        {
                            var celula = celulas[i];

                            // Código (geralmente números curtos ou alfanuméricos)
                            if (string.IsNullOrEmpty(codigo) && celula.Length <= 20 && !celula.Contains(" "))
                            {
                                codigo = celula;
                                continue;
                            }

                            // Descrição (texto longo, geralmente a primeira célula com texto)
                            if (string.IsNullOrEmpty(descricao) && celula.Length > 5 && !Regex.IsMatch(celula, @"^[\d\s,\.]+$"))
                            {
                                descricao = celula;
                                continue;
                            }

                            // Quantidade (número com até 3 decimais)
                            if (quantidade == 0 && Regex.IsMatch(celula, @"^\d{1,4}[,\.]\d{1,3}$"))
                            {
                                if (decimal.TryParse(celula.Replace(".", "").Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var qtd))
                                {
                                    quantidade = qtd;
                                    continue;
                                }
                            }

                            // Unidade (texto curto: UN, KG, LT, etc)
                            if (unidade == "UN" && celula.Length <= 4 && !Regex.IsMatch(celula, @"\d"))
                            {
                                unidade = celula.ToUpper();
                                continue;
                            }

                            // Valores monetários (com 2 decimais)
                            if (Regex.IsMatch(celula, @"\d+[,\.]\d{2}"))
                            {
                                var valorStr = celula.Replace(".", "").Replace(",", ".");
                                if (decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var valor))
                                {
                                    if (valorUnitario == 0)
                                        valorUnitario = valor;
                                    else if (valorTotal == 0)
                                        valorTotal = valor;
                                }
                            }
                        }

                        // Validar dados extraídos
                        if (string.IsNullOrEmpty(descricao))
                            descricao = $"Produto {itens.Count + 1}";

                        if (string.IsNullOrEmpty(codigo))
                            codigo = $"{itens.Count + 1:000}";

                        if (quantidade == 0)
                            quantidade = 1;

                        if (valorTotal == 0 && valorUnitario > 0)
                            valorTotal = valorUnitario * quantidade;

                        if (valorUnitario == 0 && valorTotal > 0 && quantidade > 0)
                            valorUnitario = valorTotal / quantidade;

                        // Só adicionar se tiver descrição e valor
                        if (!string.IsNullOrEmpty(descricao) && valorTotal > 0)
                        {
                            var item = new NFCeItem
                            {
                                Id = Guid.NewGuid().ToString(),
                                NFCeId = nfceId,
                                Codigo = codigo,
                                Descricao = descricao.Length > 100 ? descricao.Substring(0, 100) : descricao,
                                Quantidade = quantidade,
                                UnidadeMedida = unidade,
                                ValorUnitario = valorUnitario,
                                ValorTotal = valorTotal,
                                Categoria = "Diversos"
                            };

                            itens.Add(item);
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Item extraído: {item.Descricao} | Qtd: {item.Quantidade} | Vl.Unit: {item.ValorUnitario:F2} | Vl.Total: {item.ValorTotal:F2}");
                        }
                    }

                    if (itens.Count > 0)
                        break; // Parou na primeira tabela com itens
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro em TentarExtrairDeTabelaEstruturada: {ex.Message}");
            }

            return itens;
        }

        private List<NFCeItem> TentarExtrairComPadroesSEFAZOLD(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                // Padrões específicos conhecidos de diferentes SEFAZ
                var padroes = new[]
                {
                    // Padrão 1: Classe CSS "item" ou "produto"
                    @"<tr[^>]*class=[""']?(?:item|produto)[""']?[^>]*>(.*?)</tr>",

                    // Padrão 2: ID contendo "item" ou "produto"
                    @"<tr[^>]*id=[""']?[^""']*(?:item|produto)[^""']*[""']?[^>]*>(.*?)</tr>",

                    // Padrão 3: Linhas que começam com número (código/item)
                    @"<tr[^>]*>\s*<td[^>]*>\s*(\d+)\s*</td>\s*<td[^>]*>([^<]+)</td>(.*?)</tr>"
                };

                foreach (var padrao in padroes)
                {
                    var matches = Regex.Matches(html, padrao, RegexOptions.IgnoreCase | RegexOptions.Singleline);

                    foreach (Match match in matches)
                    {
                        var itemHtml = match.Value;

                        // Extrair células
                        var celulas = Regex.Matches(itemHtml, @"<td[^>]*>(.*?)</td>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                        if (celulas.Count >= 4)
                        {
                            var valores = new List<string>();
                            foreach (Match cel in celulas)
                            {
                                var texto = Regex.Replace(cel.Groups[1].Value, @"<[^>]+>", " ");
                                texto = Regex.Replace(texto, @"\s+", " ").Trim();
                                valores.Add(texto);
                            }

                            // Processar valores extraídos
                            string codigo = valores.Count > 0 ? valores[0] : $"{itens.Count + 1:000}";
                            string descricao = valores.Count > 1 ? valores[1] : $"Produto {itens.Count + 1}";

                            decimal quantidade = 1;
                            string unidade = "UN";
                            decimal valorUnitario = 0;
                            decimal valorTotal = 0;

                            // Extrair números das células restantes
                            for (int i = 2; i < valores.Count; i++)
                            {
                                var valor = valores[i];

                                // É unidade de medida?
                                if (valor.Length <= 4 && !Regex.IsMatch(valor, @"\d"))
                                {
                                    unidade = valor.ToUpper();
                                    continue;
                                }

                                // É número?
                                var valorLimpo = valor.Replace(".", "").Replace(",", ".");
                                if (decimal.TryParse(valorLimpo, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var num))
                                {
                                    // Quantidade ou valor?
                                    if (num < 1000 && num.ToString().Contains(".") && num.ToString().Split('.')[1].Length <= 3)
                                        quantidade = num;
                                    else if (valorUnitario == 0)
                                        valorUnitario = num;
                                    else if (valorTotal == 0)
                                        valorTotal = num;
                                }
                            }

                            if (valorTotal == 0 && valorUnitario > 0)
                                valorTotal = valorUnitario * quantidade;

                            if (valorTotal > 0)
                            {
                                var item = new NFCeItem
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    NFCeId = nfceId,
                                    Codigo = codigo,
                                    Descricao = descricao.Length > 100 ? descricao.Substring(0, 100) : descricao,
                                    Quantidade = quantidade,
                                    UnidadeMedida = unidade,
                                    ValorUnitario = valorUnitario,
                                    ValorTotal = valorTotal,
                                    Categoria = "Diversos"
                                };

                                itens.Add(item);
                                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Item SEFAZ: {item.Descricao} - R$ {item.ValorTotal:F2}");
                            }
                        }
                    }

                    if (itens.Count > 0)
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro em TentarExtrairComPadroesSEFAZ: {ex.Message}");
            }

            return itens;
        }

        private List<NFCeItem> TentarExtracaoGenericaOLD(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                // Extração super genérica: pegar todas as linhas de tabela e tentar interpretar
                var linhas = Regex.Matches(html, @"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                foreach (Match linha in linhas)
                {
                    var celulas = Regex.Matches(linha.Groups[1].Value, @"<td[^>]*>(.*?)</td>", RegexOptions.IgnoreCase | RegexOptions.Singleline);

                    if (celulas.Count >= 3)
                    {
                        var textos = new List<string>();
                        foreach (Match cel in celulas)
                        {
                            var texto = Regex.Replace(cel.Groups[1].Value, @"<[^>]+>", " ");
                            texto = Regex.Replace(texto, @"\s+", " ").Trim();
                            textos.Add(texto);
                        }

                        // Verificar se parece um item (tem texto e valores)
                        bool temTexto = textos.Any(t => t.Length > 5 && !Regex.IsMatch(t, @"^[\d\s,\.\$R]+$"));
                        bool temValorMonetario = textos.Any(t => Regex.IsMatch(t, @"\d+[,\.]\d{2}$"));

                        if (temTexto && temValorMonetario)
                        {
                            string descricao = textos.FirstOrDefault(t => t.Length > 5 && !Regex.IsMatch(t, @"^[\d\s,\.\$R]+$")) ?? $"Produto {itens.Count + 1}";
                            decimal valorTotal = 0;

                            foreach (var texto in textos)
                            {
                                if (Regex.IsMatch(texto, @"\d+[,\.]\d{2}$"))
                                {
                                    var valorStr = texto.Replace(".", "").Replace(",", ".");
                                    if (decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val))
                                    {
                                        if (val > valorTotal)
                                            valorTotal = val;
                                    }
                                }
                            }

                            if (valorTotal > 0)
                            {
                                var item = new NFCeItem
                                {
                                    Id = Guid.NewGuid().ToString(),
                                    NFCeId = nfceId,
                                    Codigo = $"{itens.Count + 1:000}",
                                    Descricao = descricao.Length > 100 ? descricao.Substring(0, 100) : descricao,
                                    Quantidade = 1,
                                    UnidadeMedida = "UN",
                                    ValorUnitario = valorTotal,
                                    ValorTotal = valorTotal,
                                    Categoria = "Diversos"
                                };

                                itens.Add(item);
                                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Item genérico: {item.Descricao} - R$ {item.ValorTotal:F2}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro em TentarExtracaoGenerica: {ex.Message}");
            }

            return itens;
        }

        private string? ExtrairTextoEntreTags(string html, string tag, int indice)
        {
            var pattern = $@"<{tag}[^>]*>(.*?)</{tag}>";
            var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);

            if (matches.Count > indice)
            {
                var texto = Regex.Replace(matches[indice].Groups[1].Value, @"<[^>]+>", "").Trim();
                return string.IsNullOrWhiteSpace(texto) ? null : texto;
            }

            return null;
        }

        private decimal? ExtrairValorDecimal(string html, string pattern)
        {
            var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var valorStr = match.Groups[1].Value
                    .Replace(".", "")
                    .Replace(",", ".")
                    .Replace("R$", "")
                    .Trim();

                if (decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var valor))
                {
                    return valor;
                }
            }
            return null;
        }

        private int CalcularDigitoVerificador(string chave43)
        {
            var multiplicadores = new[] { 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            var soma = 0;

            for (int i = 0; i < 43; i++)
            {
                soma += int.Parse(chave43[i].ToString()) * multiplicadores[i];
            }

            var resto = soma % 11;
            var dv = 11 - resto;

            if (dv >= 10)
                dv = 0;

            return dv;
        }

        /// <summary>
        /// Consulta diretamente o portal de Santa Catarina usando a URL completa
        /// Usa HttpClient primeiro, depois Selenium como fallback para casos complexos
        /// </summary>
        private async Task<NFCe?> ConsultarPortalSCDiretamente(string url)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== CONSULTANDO PORTAL SC DIRETAMENTE =====");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] URL: {url}");

                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro HTTP: {response.StatusCode}");
                    return null;
                }

                var html = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] HTML recebido, tamanho: {html.Length} caracteres");

                // Extrair chave de acesso da URL para usar como ID
                var chaveAcesso = ExtrairChaveAcesso(url) ?? Guid.NewGuid().ToString();

                // Usar o parser específico do SC
                var nfce = ParsearHtmlNFCe(html, chaveAcesso);

                if (nfce != null && nfce.Itens?.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ NFC-e SC extraída com sucesso via HttpClient!");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Emitente: {nfce.NomeEmitente}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor: R$ {nfce.ValorTotal:F2}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Itens: {nfce.Itens?.Count ?? 0}");
                    return nfce;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ⚠️ HttpClient não extraiu itens, tentando Selenium...");
                    
                    // Fallback: usar Selenium para extração mais robusta
                    try
                    {
                        using var seleniumService = new SeleniumNFCeService();
                        var seleniumResult = await seleniumService.ExtractNFCeFromPortalAsync(url);
                        
                        if (seleniumResult != null && seleniumResult.Itens?.Count > 0)
                        {
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ NFC-e SC extraída com sucesso via Selenium!");
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Emitente: {seleniumResult.NomeEmitente}");
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor: R$ {seleniumResult.ValorTotal:F2}");
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Itens: {seleniumResult.Itens?.Count ?? 0}");
                            return seleniumResult;
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Selenium também falhou na extração");
                        }
                    }
                    catch (Exception seleniumEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Erro no Selenium: {seleniumEx.Message}");
                    }
                }

                return nfce; // Retorna o que conseguiu extrair, mesmo que incompleto
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro ao consultar portal SC: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        /// <summary>
        /// Método específico para extrair itens do portal da SEFAZ de Santa Catarina
        /// Baseado na estrutura específica do portal SC conforme imagem fornecida
        /// </summary>
        private List<NFCeItem> ExtrairItensSantaCatarina(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== EXTRAÇÃO SANTA CATARINA =====");

                // Verificar se é realmente do portal SC
                if (!html.Contains("sat.sef.sc.gov.br") && !html.Contains("SANTA CATARINA") && !html.Contains("SDB COMERCIO"))
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Não é portal SC, pulando extração específica");
                    return itens;
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Portal SC confirmado, iniciando extração específica");

                // Salvar uma amostra do HTML para debug
                var amostraHtml = html.Length > 1000 ? html.Substring(0, 1000) : html;
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Amostra HTML: {amostraHtml}");

                // Primeiro tentar método simples baseado em texto puro
                var itensSimplesTexto = ExtrairItensTextoSimples(html, nfceId);
                if (itensSimplesTexto.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Extração por texto simples bem-sucedida: {itensSimplesTexto.Count} itens");
                    return itensSimplesTexto;
                }

                // Padrões específicos do portal SC baseados na imagem
                // Múltiplos padrões para capturar diferentes formatos

                // Padrão 1: Formato da imagem - PRODUTO (Código: XXXX)
                var padroes = new[]
                {
                    // Padrão completo da imagem
                    @"([A-Z\s\d]+)\s*\(Código:\s*(\d+)\s*\).*?Qtde[:\s]*(\d+[,\.]\d{1,3}).*?UN[:\s]*([A-Z]{2,4}).*?Vl\.\s*Unit\.[:\s]*(\d+[,\.]\d{2}).*?Vl\.\s*Total[:\s]*(\d+[,\.]\d{2})",
                    
                    // Padrão mais flexível
                    @"([A-Z][A-Z\s\d]+)\s*\(Código[:\s]*(\d+)\).*?(\d+[,\.]\d{1,3}).*?([A-Z]{2,4}).*?(\d+[,\.]\d{2}).*?(\d+[,\.]\d{2})",
                    
                    // Padrão simples para descrição e valores
                    @"([A-Z][A-Z\s\d]{10,})\s*.*?(\d+[,\.]\d{2})\s*.*?(\d+[,\.]\d{2})"
                };

                // Tentar cada padrão até encontrar matches
                foreach (var padrao in padroes)
                {
                    var matchesSC = Regex.Matches(html, padrao, RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline);
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Padrão '{padrao.Substring(0, Math.Min(50, padrao.Length))}...' encontrou {matchesSC.Count} matches");
                    
                    if (matchesSC.Count > 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Processando {matchesSC.Count} matches do padrão atual");
                        
                        foreach (Match match in matchesSC)
                {
                    try
                    {
                        var descricao = match.Groups[1].Value.Trim();
                        var codigo = match.Groups[2].Value.Trim();
                        var quantidadeStr = match.Groups[3].Value.Replace(".", "").Replace(",", ".");
                        var unidade = match.Groups[4].Value.Trim();
                        var valorUnitarioStr = match.Groups[5].Value.Replace(".", "").Replace(",", ".");
                        var valorTotalStr = match.Groups[6].Value.Replace(".", "").Replace(",", ".");

                        if (decimal.TryParse(quantidadeStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var quantidade) &&
                            decimal.TryParse(valorUnitarioStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var valorUnitario) &&
                            decimal.TryParse(valorTotalStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var valorTotal))
                        {
                            var item = new NFCeItem
                            {
                                Id = Guid.NewGuid().ToString(),
                                NFCeId = nfceId,
                                Codigo = codigo,
                                Descricao = descricao.Length > 150 ? descricao.Substring(0, 150) : descricao,
                                Quantidade = quantidade,
                                UnidadeMedida = unidade,
                                ValorUnitario = Math.Round(valorUnitario, 2),
                                ValorTotal = Math.Round(valorTotal, 2),
                                Categoria = "Santa Catarina"
                            };

                            itens.Add(item);
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Item SC extraído: {item.Descricao} | Qtd: {item.Quantidade} | R$ {item.ValorTotal:F2}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro ao processar match SC: {ex.Message}");
                    }
                        }
                        
                        // Se encontrou itens com este padrão, parar aqui
                        if (itens.Count > 0)
                        {
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Padrão bem-sucedido, {itens.Count} itens extraídos");
                            break;
                        }
                    }
                }

                // Padrão 2: Buscar por estrutura de tabela específica do SC
                if (itens.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Tentando padrão de tabela SC...");
                    
                    // Buscar por linhas que seguem o padrão da imagem
                    var linhasTabela = Regex.Matches(html, @"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                    
                    foreach (Match linha in linhasTabela)
                    {
                        var linhaHtml = linha.Groups[1].Value;
                        var celulas = Regex.Matches(linhaHtml, @"<td[^>]*>(.*?)</td>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                        
                        if (celulas.Count >= 6) // Esperamos pelo menos 6 colunas baseado na imagem
                        {
                            var dadosCelulas = new List<string>();
                            foreach (Match celula in celulas)
                            {
                                var conteudo = Regex.Replace(celula.Groups[1].Value, @"<[^>]+>", "");
                                conteudo = System.Net.WebUtility.HtmlDecode(conteudo).Trim();
                                dadosCelulas.Add(conteudo);
                            }

                            // Verificar se é linha de produto (tem descrição e valores)
                            var temDescricao = dadosCelulas.Any(c => c.Length > 10 && !Regex.IsMatch(c, @"^[\d\s,\.R$]+$"));
                            var temValor = dadosCelulas.Any(c => Regex.IsMatch(c, @"\d+[,\.]\d{2}"));
                            
                            if (temDescricao && temValor)
                            {
                                try
                                {
                                    // Baseado na estrutura da imagem: Descrição | Código | Qtde | UN | Vl.Unit | Vl.Total
                                    var descricao = dadosCelulas.FirstOrDefault(c => c.Length > 10 && !Regex.IsMatch(c, @"^[\d\s,\.R$]+$")) ?? "";
                                    var codigo = dadosCelulas.FirstOrDefault(c => Regex.IsMatch(c, @"^\d{1,10}$")) ?? (itens.Count + 1).ToString();
                                    
                                    // Encontrar quantidade (número com até 3 decimais)
                                    var quantidade = 1m;
                                    var quantidadeStr = dadosCelulas.FirstOrDefault(c => Regex.IsMatch(c, @"^\d{1,5}[,\.]\d{1,3}$"));
                                    if (!string.IsNullOrEmpty(quantidadeStr))
                                    {
                                        decimal.TryParse(quantidadeStr.Replace(",", "."), System.Globalization.NumberStyles.Any,
                                            System.Globalization.CultureInfo.InvariantCulture, out quantidade);
                                    }

                                    // Encontrar unidade
                                    var unidade = dadosCelulas.FirstOrDefault(c => Regex.IsMatch(c, @"^[A-Z]{2,4}$")) ?? "UN";

                                    // Encontrar valores monetários
                                    var valoresMonetarios = dadosCelulas
                                        .Where(c => Regex.IsMatch(c, @"\d+[,\.]\d{2}"))
                                        .Select(c => {
                                            var valorStr = c.Replace(".", "").Replace(",", ".");
                                            decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any,
                                                System.Globalization.CultureInfo.InvariantCulture, out var valor);
                                            return valor;
                                        })
                                        .Where(v => v > 0)
                                        .OrderBy(v => v)
                                        .ToList();

                                    var valorUnitario = valoresMonetarios.FirstOrDefault();
                                    var valorTotal = valoresMonetarios.LastOrDefault();

                                    // Se só tem um valor, assumir que é o total
                                    if (valoresMonetarios.Count == 1)
                                    {
                                        valorTotal = valoresMonetarios[0];
                                        valorUnitario = valorTotal / quantidade;
                                    }

                                    if (!string.IsNullOrEmpty(descricao) && valorTotal > 0)
                                    {
                                        var item = new NFCeItem
                                        {
                                            Id = Guid.NewGuid().ToString(),
                                            NFCeId = nfceId,
                                            Codigo = codigo,
                                            Descricao = descricao.Length > 150 ? descricao.Substring(0, 150) : descricao,
                                            Quantidade = quantidade,
                                            UnidadeMedida = unidade,
                                            ValorUnitario = Math.Round(valorUnitario, 2),
                                            ValorTotal = Math.Round(valorTotal, 2),
                                            Categoria = "Santa Catarina Tabela"
                                        };

                                        itens.Add(item);
                                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Item SC tabela: {item.Descricao} | Qtd: {item.Quantidade} | R$ {item.ValorTotal:F2}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro ao processar linha SC: {ex.Message}");
                                }
                            }
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== FIM EXTRAÇÃO SC: {itens.Count} itens =====");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro na extração SC: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
            }

            return itens;
        }

        /// <summary>
        /// Método simples para extrair itens baseado em texto puro do HTML
        /// Usado como fallback quando os padrões regex não funcionam
        /// </summary>
        private List<NFCeItem> ExtrairItensTextoSimples(string html, string nfceId)
        {
            var itens = new List<NFCeItem>();

            try
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== EXTRAÇÃO TEXTO SIMPLES =====");

                // Converter HTML para texto puro
                var textoLimpo = Regex.Replace(html, @"<[^>]+>", " ");
                textoLimpo = System.Net.WebUtility.HtmlDecode(textoLimpo);
                textoLimpo = Regex.Replace(textoLimpo, @"\s+", " ");

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Texto limpo (primeiros 500 chars): {textoLimpo.Substring(0, Math.Min(500, textoLimpo.Length))}");

                // Buscar por padrões específicos da imagem SC
                // Padrão: PRODUTO KG (Código: 7698) Qtde: 0,844 UN: KG Vl. Unit.: 17,98 Vl. Total: 15,18

                var padraoTextoSC = @"([A-Z][A-Z\s\d]+?)\s*\(Código:\s*(\d+)\)\s*.*?Qtde:\s*(\d+[,\.]\d{1,3})\s*UN:\s*([A-Z]{2,4})\s*Vl\.\s*Unit\.:\s*(\d+[,\.]\d{2})\s*Vl\.\s*Total:\s*(\d+[,\.]\d{2})";

                var matches = Regex.Matches(textoLimpo, padraoTextoSC, RegexOptions.IgnoreCase);
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Encontrados {matches.Count} matches no texto simples");

                foreach (Match match in matches)
                {
                    try
                    {
                        var descricao = match.Groups[1].Value.Trim();
                        var codigo = match.Groups[2].Value.Trim();
                        var quantidadeStr = match.Groups[3].Value.Replace(",", ".");
                        var unidade = match.Groups[4].Value.Trim();
                        var valorUnitarioStr = match.Groups[5].Value.Replace(",", ".");
                        var valorTotalStr = match.Groups[6].Value.Replace(",", ".");

                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Match encontrado:");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Descrição: {descricao}");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Código: {codigo}");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Quantidade: {quantidadeStr}");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Unidade: {unidade}");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor Unit: {valorUnitarioStr}");
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService]   Valor Total: {valorTotalStr}");

                        if (decimal.TryParse(quantidadeStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var quantidade) &&
                            decimal.TryParse(valorUnitarioStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var valorUnitario) &&
                            decimal.TryParse(valorTotalStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out var valorTotal))
                        {
                            var item = new NFCeItem
                            {
                                Id = Guid.NewGuid().ToString(),
                                NFCeId = nfceId,
                                Codigo = codigo,
                                Descricao = descricao.Length > 150 ? descricao.Substring(0, 150) : descricao,
                                Quantidade = quantidade,
                                UnidadeMedida = unidade,
                                ValorUnitario = Math.Round(valorUnitario, 2),
                                ValorTotal = Math.Round(valorTotal, 2),
                                Categoria = "SC Texto Simples"
                            };

                            itens.Add(item);
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ✅ Item extraído por texto simples: {item.Descricao} | R$ {item.ValorTotal:F2}");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ❌ Falha ao converter valores numéricos");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro ao processar match texto simples: {ex.Message}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] ===== FIM EXTRAÇÃO TEXTO SIMPLES: {itens.Count} itens =====");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] Erro na extração texto simples: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeApiService] StackTrace: {ex.StackTrace}");
            }

            return itens;
        }

        #endregion
    }
}
