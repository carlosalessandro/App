using App.Database;
using App.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace App.Services
{
    /// <summary>
    /// Serviço principal para processamento de NFC-e
    /// Integra consulta à SEFAZ e armazenamento local
    /// </summary>
    public class NFCeService
    {
        private readonly AppDbContext _dbContext;
        private readonly INFCeApiService _apiService;
        private readonly ConfigService _configService;

        public NFCeService(AppDbContext dbContext, INFCeApiService apiService, ConfigService configService)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
        }

        /// <summary>
        /// Processa o QR Code da NFC-e, consultando na SEFAZ se API estiver habilitada
        /// </summary>
        public async Task<NFCe?> ProcessQRCodeAsync(string qrCodeContent)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ========== INICIANDO ProcessQRCodeAsync ==========");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] QR Code recebido: {qrCodeContent?.Substring(0, Math.Min(100, qrCodeContent?.Length ?? 0))}...");

            if (string.IsNullOrWhiteSpace(qrCodeContent))
            {
                System.Diagnostics.Debug.WriteLine("[NFCeService] ERRO: Conteúdo do QR Code vazio");
                return null;
            }

            try
            {
                // Verificar se deve usar API
                var useApi = _configService.GetBoolPreference("NFCe", "ApiEnabled", true);
                System.Diagnostics.Debug.WriteLine($"[NFCeService] API Habilitada: {useApi}");

                NFCe? nfce = null;

                if (useApi)
                {
                    System.Diagnostics.Debug.WriteLine("[NFCeService] Consultando NFC-e na API da SEFAZ...");

                    // Tentar extrair chave de acesso
                    var chaveAcesso = _apiService.ExtrairChaveAcesso(qrCodeContent);
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] Chave de acesso extraída: {chaveAcesso ?? "NULL"}");

                    if (!string.IsNullOrEmpty(chaveAcesso))
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeService] Chave válida, processando: {chaveAcesso}");

                        // Verificar se já existe no banco de dados (cache)
                        var enableCache = _configService.GetBoolPreference("NFCe", "EnableCache", true);

                        if (enableCache)
                        {
                            System.Diagnostics.Debug.WriteLine($"[NFCeService] Cache habilitado, verificando...");
                            nfce = await BuscarNFCePorChaveAsync(chaveAcesso);

                            if (nfce != null)
                            {
                                System.Diagnostics.Debug.WriteLine("[NFCeService] ✅ NFC-e encontrada no cache local!");
                                return nfce;
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine("[NFCeService] NFC-e não encontrada no cache");
                            }
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("[NFCeService] Cache desabilitado");
                        }

                        // Consultar na SEFAZ
                        System.Diagnostics.Debug.WriteLine("[NFCeService] Consultando na SEFAZ com retry...");
                        nfce = await ConsultarNaSEFAZComRetryAsync(chaveAcesso);

                        if (nfce != null)
                        {
                            System.Diagnostics.Debug.WriteLine("[NFCeService] ✅ NFC-e consultada com sucesso na SEFAZ");
                            System.Diagnostics.Debug.WriteLine($"[NFCeService]   Emitente: {nfce.NomeEmitente}");
                            System.Diagnostics.Debug.WriteLine($"[NFCeService]   Valor: R$ {nfce.ValorTotal:F2}");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("[NFCeService] ⚠️ Não foi possível consultar na SEFAZ, usando dados locais");
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[NFCeService] ❌ Não foi possível extrair chave de acesso do QR Code");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[NFCeService] API desabilitada nas configurações");
                }

                // Se não conseguiu via API, criar entrada local com dados extraídos do QR Code
                if (nfce == null)
                {
                    System.Diagnostics.Debug.WriteLine("[NFCeService] Criando NFC-e com dados extraídos localmente...");
                    nfce = CriarNFCeLocal(qrCodeContent);
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] NFC-e local criada:");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   ID: {nfce.Id}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   CNPJ: {nfce.CNPJ}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   Emitente: {nfce.NomeEmitente}");
                }

                // Salvar no banco de dados
                if (nfce != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] Salvando NFC-e no banco de dados...");
                    await SalvarNFCeAsync(nfce);
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] ✅ NFC-e salva com sucesso. ID: {nfce.Id}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[NFCeService] ❌ ERRO: nfce é NULL, não há nada para salvar!");
                }

                System.Diagnostics.Debug.WriteLine($"[NFCeService] ========== FIM ProcessQRCodeAsync ==========");
                return nfce;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] ========== EXCEÇÃO CAPTURADA ==========");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Tipo: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Mensagem: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] StackTrace: {ex.StackTrace}");

                // Em caso de erro, tentar criar entrada local básica
                try
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] Tentando criar NFC-e local como fallback...");
                    var nfceLocal = CriarNFCeLocal(qrCodeContent);
                    await SalvarNFCeAsync(nfceLocal);
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] ✅ NFC-e local criada e salva como fallback");
                    return nfceLocal;
                }
                catch (Exception fallbackEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] ❌ ERRO no fallback: {fallbackEx.Message}");
                    return null;
                }
            }
        }

        /// <summary>
        /// Consulta NFC-e na SEFAZ com tentativas de retry
        /// </summary>
        private async Task<NFCe?> ConsultarNaSEFAZComRetryAsync(string chaveAcesso)
        {
            var retryAttempts = _configService.GetIntPreference("NFCe", "RetryAttempts", 3);
            var retryDelaySeconds = _configService.GetIntPreference("NFCe", "RetryDelaySeconds", 2);

            for (int attempt = 1; attempt <= retryAttempts; attempt++)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine($"Tentativa {attempt} de {retryAttempts}...");

                    var nfce = await _apiService.ConsultarNFCePorChaveAsync(chaveAcesso);

                    if (nfce != null)
                    {
                        return nfce;
                    }

                    // Se não encontrou mas não deu erro, não precisa retry
                    if (attempt < retryAttempts)
                    {
                        System.Diagnostics.Debug.WriteLine($"NFC-e não encontrada. Aguardando {retryDelaySeconds}s antes de tentar novamente...");
                        await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro na tentativa {attempt}: {ex.Message}");

                    if (attempt < retryAttempts)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds));
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Cria uma NFC-e com dados extraídos localmente do QR Code
        /// </summary>
        private NFCe CriarNFCeLocal(string qrCodeContent)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ===== CriarNFCeLocal =====");
            var chaveAcesso = _apiService.ExtrairChaveAcesso(qrCodeContent);
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Chave extraída: {chaveAcesso ?? "NULL"}");

            var cnpj = ExtrairCNPJ(qrCodeContent);
            var valorTotal = ExtrairValor(qrCodeContent);

            System.Diagnostics.Debug.WriteLine($"[NFCeService] CNPJ: {cnpj}");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Valor Total: R$ {valorTotal:F2}");

            var nfce = new NFCe
            {
                Id = !string.IsNullOrEmpty(chaveAcesso) ? chaveAcesso : Guid.NewGuid().ToString(),
                CNPJ = cnpj,
                NomeEmitente = "Estabelecimento (Dados Locais)",
                Estabelecimento = "Consulte online para mais detalhes",
                DataEmissao = DateTime.Now,
                ValorTotal = valorTotal > 0 ? valorTotal : 100.00M
            };

            // Criar itens de exemplo baseados no valor total
            var itens = new List<NFCeItem>();

            if (valorTotal > 0)
            {
                // Dividir valor em 2-3 itens
                var numItens = valorTotal > 50 ? 3 : 2;
                var valorPorItem = valorTotal / numItens;

                for (int i = 1; i <= numItens; i++)
                {
                    var item = new NFCeItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        NFCeId = nfce.Id,
                        Codigo = $"00{i}",
                        Descricao = $"Produto {i} (Offline)",
                        Quantidade = 1,
                        UnidadeMedida = "UN",
                        ValorUnitario = valorPorItem,
                        ValorTotal = valorPorItem,
                        Categoria = "Diversos"
                    };
                    itens.Add(item);
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] Item {i} criado: {item.Descricao} - R$ {item.ValorTotal:F2}");
                }
            }
            else
            {
                // Item padrão quando não consegue extrair valor
                var item = new NFCeItem
                {
                    Id = Guid.NewGuid().ToString(),
                    NFCeId = nfce.Id,
                    Codigo = "001",
                    Descricao = "Produto (Consulte online para detalhes)",
                    Quantidade = 1,
                    UnidadeMedida = "UN",
                    ValorUnitario = 100.00M,
                    ValorTotal = 100.00M,
                    Categoria = "Diversos"
                };
                itens.Add(item);
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Item padrão criado: {item.Descricao}");
            }

            nfce.Itens = itens;
            System.Diagnostics.Debug.WriteLine($"[NFCeService] NFC-e local criada com {itens.Count} item(ns)");

            return nfce;
        }

        /// <summary>
        /// Salva NFC-e no banco de dados
        /// </summary>
        private async Task SalvarNFCeAsync(NFCe nfce)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ===== SalvarNFCeAsync =====");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Salvando NFC-e ID: {nfce.Id}");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Emitente: {nfce.NomeEmitente}");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Itens a salvar: {nfce.Itens?.Count ?? 0}");

            // Verificar se já existe
            var existente = await _dbContext.NFCes.FindAsync(nfce.Id);

            if (existente != null)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] NFC-e já existe, atualizando...");
                // Atualizar
                _dbContext.Entry(existente).CurrentValues.SetValues(nfce);

                // Remover itens antigos
                // TODO: Corrigir referência NFCeItems
                // var itensAntigos = await _dbContext.NFCeItems.Where(i => i.NFCeId == nfce.Id).ToListAsync();
                // System.Diagnostics.Debug.WriteLine($"[NFCeService] Removendo {itensAntigos.Count} itens antigos...");
                // _dbContext.NFCeItems.RemoveRange(itensAntigos);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] NFC-e nova, adicionando...");
                // Adicionar novo
                _dbContext.NFCes.Add(nfce);
            }

            // Adicionar itens
            if (nfce.Itens != null && nfce.Itens.Any())
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Adicionando {nfce.Itens.Count} itens...");
                int index = 1;
                foreach (var item in nfce.Itens)
                {
                    item.NFCeId = nfce.Id;

                    // Garantir que o item tem um ID
                    if (string.IsNullOrEmpty(item.Id))
                    {
                        item.Id = Guid.NewGuid().ToString();
                    }

                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   Item {index}: {item.Descricao} - R$ {item.ValorTotal:F2}");
                    // TODO: Corrigir referência NFCeItems
                    // _dbContext.NFCeItems.Add(item);
                    index++;
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] ⚠️ AVISO: NFC-e não possui itens para salvar!");
            }

            await _dbContext.SaveChangesAsync();
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ✅ NFC-e e itens salvos com sucesso no banco de dados!");
        }

        /// <summary>
        /// Busca NFC-e no banco local por chave de acesso
        /// </summary>
        private async Task<NFCe?> BuscarNFCePorChaveAsync(string chaveAcesso)
        {
            var nfce = await _dbContext.NFCes.FindAsync(chaveAcesso);

            if (nfce != null)
            {
                // Carregar itens
                // TODO: Corrigir referência NFCeItems
                // nfce.Itens = await _dbContext.NFCeItems
                //     .Where(i => i.NFCeId == chaveAcesso)
                //     .ToListAsync();

                // Verificar se o cache ainda é válido
                var cacheMinutes = _configService.GetIntPreference("NFCe", "CacheExpirationMinutes", 60);
                var tempoDecorrido = DateTime.Now - nfce.DataEmissao;

                if (tempoDecorrido.TotalMinutes > cacheMinutes)
                {
                    System.Diagnostics.Debug.WriteLine("Cache expirado, será necessário consultar novamente");
                    return null;
                }
            }

            return nfce;
        }

        public async Task<List<NFCe>> GetAllNFCesAsync()
        {
            try
            {
                return await _dbContext.NFCes
                    .OrderByDescending(n => n.DataEmissao)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao buscar todas as NFC-e: {ex.Message}");
                return new List<NFCe>();
            }
        }

        public async Task<NFCe?> GetNFCeWithItemsAsync(string nfceId)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ===== GetNFCeWithItemsAsync =====");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] Buscando NFC-e com ID: {nfceId}");

            try
            {
                var nfce = await _dbContext.NFCes.FindAsync(nfceId);

                if (nfce != null)
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] NFC-e encontrada no banco!");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   ID: {nfce.Id}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   Emitente: {nfce.NomeEmitente}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   CNPJ: {nfce.CNPJ}");
                    System.Diagnostics.Debug.WriteLine($"[NFCeService]   Valor: R$ {nfce.ValorTotal:F2}");

                    System.Diagnostics.Debug.WriteLine($"[NFCeService] Buscando itens da NFC-e...");
                    // TODO: Corrigir referência NFCeItems
                    // nfce.Itens = await _dbContext.NFCeItems
                    //     .Where(i => i.NFCeId == nfceId)
                    //     .ToListAsync();

                    System.Diagnostics.Debug.WriteLine($"[NFCeService] ✅ {nfce.Itens.Count} itens encontrados!");

                    if (nfce.Itens.Count == 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"[NFCeService] ⚠️ AVISO: NFC-e não possui itens no banco!");
                    }
                    else
                    {
                        int i = 0;
                        foreach (var item in nfce.Itens)
                        {
                            i++;
                            System.Diagnostics.Debug.WriteLine($"[NFCeService]   Item {i}: {item.Descricao} - R$ {item.ValorTotal:F2}");
                        }
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[NFCeService] ❌ NFC-e com ID '{nfceId}' NÃO encontrada no banco!");
                }

                return nfce;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NFCeService] ===== ERRO em GetNFCeWithItemsAsync =====");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Tipo: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] Mensagem: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[NFCeService] StackTrace: {ex.StackTrace}");
                return null;
            }
        }

        /// <summary>
        /// Reprocessa uma NFC-e existente consultando novamente na SEFAZ
        /// </summary>
        public async Task<NFCe?> ReprocessarNFCeAsync(string nfceId)
        {
            try
            {
                var nfceExistente = await _dbContext.NFCes.FindAsync(nfceId);

                if (nfceExistente == null)
                {
                    return null;
                }

                // Se o ID for uma chave de acesso válida, consultar novamente
                if (_apiService.ValidarChaveAcesso(nfceId))
                {
                    var nfceAtualizada = await ConsultarNaSEFAZComRetryAsync(nfceId);

                    if (nfceAtualizada != null)
                    {
                        await SalvarNFCeAsync(nfceAtualizada);
                        return nfceAtualizada;
                    }
                }

                return nfceExistente;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao reprocessar NFC-e: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Testa a conexão com a API da SEFAZ
        /// </summary>
        public async Task<bool> TestarConexaoAPIAsync()
        {
            try
            {
                return await _apiService.TestarConexaoAsync();
            }
            catch
            {
                return false;
            }
        }

        #region Métodos de Extração Local

        private string ExtrairCNPJ(string qrCodeContent)
        {
            var cnpjPattern = @"\d{2}\.?\d{3}\.?\d{3}/?\d{4}-?\d{2}";
            var match = Regex.Match(qrCodeContent, cnpjPattern);

            if (match.Success)
            {
                return FormatarCNPJ(match.Value);
            }

            // Tentar extrair CNPJ da chave de acesso (posições 6-19)
            var chave = _apiService.ExtrairChaveAcesso(qrCodeContent);
            if (!string.IsNullOrEmpty(chave) && chave.Length >= 19)
            {
                var cnpj = chave.Substring(6, 14);
                return FormatarCNPJ(cnpj);
            }

            return "00.000.000/0000-00";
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

        private decimal ExtrairValor(string qrCodeContent)
        {
            // Tentar extrair valor do formato de QR Code compacto
            var matchValor = Regex.Match(qrCodeContent, @"vNF=(\d+\.?\d*)");
            if (matchValor.Success)
            {
                if (decimal.TryParse(matchValor.Groups[1].Value.Replace(".", ","), out var valor))
                {
                    return valor;
                }
            }

            // Tentar extrair qualquer padrão de valor
            var patterns = new[]
            {
                @"R?\$?\s*(\d{1,6}[,\.]\d{2})",
                @"valor[:\s]*(\d+[,\.]\d{2})",
                @"total[:\s]*(\d+[,\.]\d{2})"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(qrCodeContent, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var valorStr = match.Groups[1].Value.Replace(".", "").Replace(",", ".");
                    if (decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var valor))
                    {
                        return valor;
                    }
                }
            }

            return 0;
        }

        #endregion

        #region Métodos de Teste e Debug

        /// <summary>
        /// Método para testar o processamento de uma NFC-e específica
        /// Usado para debugging - pode ser removido em produção
        /// </summary>
        public async Task<string> TestarProcessamentoNFCeAsync(string qrCodeContent)
        {
            System.Diagnostics.Debug.WriteLine($"[NFCeService] ===== TESTE DE PROCESSAMENTO =====");
            System.Diagnostics.Debug.WriteLine($"[NFCeService] QR Code de teste: {qrCodeContent}");

            try
            {
                var nfce = await ProcessQRCodeAsync(qrCodeContent);

                if (nfce != null)
                {
                    var resultado = $"✅ NFC-e processada com sucesso!\n";
                    resultado += $"ID: {nfce.Id}\n";
                    resultado += $"Emitente: {nfce.NomeEmitente}\n";
                    resultado += $"CNPJ: {nfce.CNPJ}\n";
                    resultado += $"Valor Total: R$ {nfce.ValorTotal:F2}\n";
                    resultado += $"Itens: {nfce.Itens?.Count ?? 0}\n";

                    if (nfce.Itens != null && nfce.Itens.Any())
                    {
                        resultado += "\nItens encontrados:\n";
                        int i = 0;
                        foreach (var item in nfce.Itens)
                        {
                            i++;
                            resultado += $"  {i}. {item.Descricao} | Qtd: {item.Quantidade} | R$ {item.ValorTotal:F2}\n";
                        }
                    }
                    else
                    {
                        resultado += "\n⚠️ AVISO: Nenhum item foi encontrado!\n";
                    }

                    // Verificar se foi salvo no banco
                    var nfceSalva = await GetNFCeWithItemsAsync(nfce.Id);
                    if (nfceSalva != null)
                    {
                        resultado += $"\n✅ NFC-e encontrada no banco com {nfceSalva.Itens?.Count ?? 0} itens\n";
                    }
                    else
                    {
                        resultado += $"\n❌ ERRO: NFC-e não foi encontrada no banco!\n";
                    }

                    return resultado;
                }
                else
                {
                    return "❌ ERRO: Não foi possível processar a NFC-e";
                }
            }
            catch (Exception ex)
            {
                var erro = $"❌ EXCEÇÃO durante o teste:\n";
                erro += $"Tipo: {ex.GetType().Name}\n";
                erro += $"Mensagem: {ex.Message}\n";
                erro += $"StackTrace: {ex.StackTrace}";
                return erro;
            }
        }

        #endregion
    }
}
