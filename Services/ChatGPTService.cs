using App.Models;
using App.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace App.Services
{
    public class ChatGPTService : IChatGPTService
    {
        private readonly ConfigService _configService;
        private readonly List<string> _conversationHistory;

        public ChatGPTService(ConfigService configService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));

            _conversationHistory = new List<string>
            {
                "System: Você é um assistente especializado em análise de notas fiscais e finanças pessoais. Forneça respostas claras, precisas e úteis sobre gastos, economia e gestão financeira."
            };
        }

        public List<string> GetConversationHistory()
        {
            return _conversationHistory;
        }

        public async Task<string> ObterRespostaAsync(string pergunta)
        {
            if (string.IsNullOrWhiteSpace(pergunta))
            {
                return "Por favor, faça uma pergunta.";
            }

            await Task.Delay(100); // Simular operação assíncrona

            // Adicionar a pergunta do usuário ao histórico
            _conversationHistory.Add($"User: {pergunta}");

            // Verificar se a API está configurada
            var apiKey = _configService.GetFromPreferences("OpenAI", "ApiKey", string.Empty);

            string resposta;

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                resposta = "Serviço ChatGPT não configurado. Configure a API Key nas configurações para usar este recurso.";
            }
            else
            {
                // TODO: Implementar cliente OpenAI quando a API estiver funcionando
                // Por enquanto, retornar resposta simulada
                resposta = GerarRespostaSimulada(pergunta);
            }

            _conversationHistory.Add($"Assistant: {resposta}");

            return resposta;
        }

        public async Task<string> AnalisarNotaFiscalAsync(string conteudoNota)
        {
            if (string.IsNullOrWhiteSpace(conteudoNota))
            {
                return "Conteúdo da nota fiscal inválido.";
            }

            await Task.Delay(100); // Simular operação assíncrona

            var apiKey = _configService.GetFromPreferences("OpenAI", "ApiKey", string.Empty);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return "Análise de nota fiscal não disponível. Configure a API ChatGPT nas configurações.";
            }

            // TODO: Implementar análise real com OpenAI
            return "Análise de nota fiscal temporariamente indisponível. Configure a API ChatGPT nas configurações.";
        }

        public async Task<string> AnalisarNotaFiscalAsync(NFCe nota)
        {
            if (nota == null)
            {
                return "Nota fiscal inválida.";
            }

            await Task.Delay(100); // Simular operação assíncrona

            var analise = $"📋 **ANÁLISE DA NOTA FISCAL**\n\n";
            analise += $"🏪 **Estabelecimento:** {nota.NomeEmitente}\n";
            analise += $"📅 **Data:** {nota.DataEmissao:dd/MM/yyyy HH:mm}\n";
            analise += $"🆔 **CNPJ:** {nota.CNPJ}\n\n";

            if (nota.Itens != null && nota.Itens.Any())
            {
                analise += $"🛒 **PRODUTOS ADQUIRIDOS ({nota.Itens.Count} item(ns)):**\n\n";

                var totalItens = 0m;
                foreach (var item in nota.Itens.OrderBy(i => i.Descricao))
                {
                    analise += $"▪️ **{item.Descricao}**\n";
                    analise += $"   • Quantidade: {item.Quantidade:N3} {item.UnidadeMedida}\n";
                    analise += $"   • Valor Unitário: R$ {item.ValorUnitario:N2}\n";
                    analise += $"   • Valor Total: R$ {item.ValorTotal:N2}\n\n";
                    totalItens += item.ValorTotal;
                }

                analise += $"💰 **RESUMO FINANCEIRO:**\n";
                analise += $"• Total dos Itens: R$ {totalItens:N2}\n";
                analise += $"• **Valor Total da Nota: R$ {nota.ValorTotal:N2}**\n\n";

                // Análise de gastos
                var itemMaisCaro = nota.Itens.OrderByDescending(i => i.ValorTotal).First();
                var mediaValorItem = nota.Itens.Average(i => i.ValorTotal);

                analise += $"📊 **ANÁLISE DE GASTOS:**\n";
                analise += $"• Item mais caro: {itemMaisCaro.Descricao} (R$ {itemMaisCaro.ValorTotal:N2})\n";
                analise += $"• Valor médio por item: R$ {mediaValorItem:N2}\n";
                analise += $"• Quantidade total de produtos: {nota.Itens.Sum(i => i.Quantidade):N3}\n\n";

                analise += $"💡 **OBSERVAÇÕES:**\n";
                analise += $"• Esta compra representa {(itemMaisCaro.ValorTotal / nota.ValorTotal * 100):N1}% do valor total concentrado no item mais caro\n";
                analise += $"• Média de R$ {(nota.ValorTotal / nota.Itens.Count):N2} por tipo de produto\n";
            }
            else
            {
                analise += $"⚠️ **Nenhum item encontrado nesta nota fiscal.**\n";
                analise += $"💰 **Valor Total: R$ {nota.ValorTotal:N2}**\n";
            }

            return analise;
        }

        public async Task<string> ObterRecomendacoesAsync(List<NFCe> notas)
        {
            if (notas == null || !notas.Any())
            {
                return "Não foi possível gerar recomendações. Não há notas fiscais disponíveis.";
            }

            await Task.Delay(100); // Simular operação assíncrona

            // Análise detalhada dos gastos reais
            var totalGasto = notas.Sum(n => n.ValorTotal);
            var mediaGasto = totalGasto / notas.Count;
            var gastoMaisAlto = notas.Max(n => n.ValorTotal);
            var gastoMaisBaixo = notas.Min(n => n.ValorTotal);
            var notaMaisCara = notas.OrderByDescending(n => n.ValorTotal).First();
            var notaMaisBarata = notas.OrderBy(n => n.ValorTotal).First();

            // Análise por estabelecimento
            var gastosPorEstabelecimento = notas
                .GroupBy(n => n.NomeEmitente)
                .Select(g => new { Estabelecimento = g.Key, Total = g.Sum(n => n.ValorTotal), Quantidade = g.Count() })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToList();

            // Análise temporal
            var gastosUltimos30Dias = notas.Where(n => n.DataEmissao >= DateTime.Now.AddDays(-30)).Sum(n => n.ValorTotal);
            var notasUltimos30Dias = notas.Count(n => n.DataEmissao >= DateTime.Now.AddDays(-30));

            // Análise de itens (se disponível)
            var todosItens = notas.SelectMany(n => n.Itens ?? new List<NFCeItem>()).ToList();
            var totalItens = todosItens.Count;
            var quantidadeTotalProdutos = todosItens.Sum(i => i.Quantidade);

            var recomendacao = $"📊 **ANÁLISE FINANCEIRA DETALHADA**\n\n";
            recomendacao += $"🧾 **RESUMO GERAL ({notas.Count} notas fiscais):**\n";
            recomendacao += $"• **Total gasto:** R$ {totalGasto:N2}\n";
            recomendacao += $"• **Média por compra:** R$ {mediaGasto:N2}\n";
            recomendacao += $"• **Maior compra:** R$ {gastoMaisAlto:N2} ({notaMaisCara.NomeEmitente})\n";
            recomendacao += $"• **Menor compra:** R$ {gastoMaisBaixo:N2} ({notaMaisBarata.NomeEmitente})\n\n";

            if (notasUltimos30Dias > 0)
            {
                recomendacao += $"📅 **ÚLTIMOS 30 DIAS:**\n";
                recomendacao += $"• Gasto: R$ {gastosUltimos30Dias:N2} ({notasUltimos30Dias} compras)\n";
                recomendacao += $"• Média diária: R$ {(gastosUltimos30Dias / 30):N2}\n\n";
            }

            if (gastosPorEstabelecimento.Any())
            {
                recomendacao += $"🏪 **TOP ESTABELECIMENTOS:**\n";
                foreach (var gasto in gastosPorEstabelecimento)
                {
                    var percentual = (gasto.Total / totalGasto) * 100;
                    recomendacao += $"• {gasto.Estabelecimento}: R$ {gasto.Total:N2} ({percentual:N1}% - {gasto.Quantidade} compras)\n";
                }
                recomendacao += "\n";
            }

            if (totalItens > 0)
            {
                recomendacao += $"🛒 **PRODUTOS:**\n";
                recomendacao += $"• Total de tipos de produtos: {totalItens}\n";
                recomendacao += $"• Quantidade total adquirida: {quantidadeTotalProdutos:N3}\n";
                recomendacao += $"• Média de itens por compra: {(totalItens / (decimal)notas.Count):N1}\n\n";
            }

            recomendacao += $"💡 **RECOMENDAÇÕES PERSONALIZADAS:**\n";
            
            if (mediaGasto > 100)
            {
                recomendacao += $"• Sua média de R$ {mediaGasto:N2} por compra está acima de R$ 100. Considere fazer compras menores e mais frequentes\n";
            }
            
            if (gastosPorEstabelecimento.Any() && gastosPorEstabelecimento.First().Total / totalGasto > 0.5m)
            {
                recomendacao += $"• Você concentra {((gastosPorEstabelecimento.First().Total / totalGasto) * 100):N1}% dos gastos em {gastosPorEstabelecimento.First().Estabelecimento}. Considere diversificar seus locais de compra\n";
            }

            recomendacao += $"• Monitore seus gastos semanalmente usando este aplicativo\n";
            recomendacao += $"• Estabeleça um limite mensal baseado na sua média atual de R$ {(totalGasto / Math.Max(1, (DateTime.Now - notas.Min(n => n.DataEmissao)).Days / 30)):N2}/mês\n";
            recomendacao += $"• Use a função de análise por categoria para identificar onde economizar";

            return recomendacao;
        }

        private string GerarRespostaSimulada(string pergunta)
        {
            var perguntaLower = pergunta.ToLower();

            if (perguntaLower.Contains("gasto") || perguntaLower.Contains("gastar"))
            {
                return "💰 **Controle de Gastos:**\n\n" +
                       "• **Registre todas as compras** - Use este app para escanear QR codes das suas notas fiscais\n" +
                       "• **Defina um orçamento mensal** baseado na sua renda\n" +
                       "• **Revise semanalmente** seus gastos no dashboard\n" +
                       "• **Categorize suas despesas** para identificar onde está gastando mais\n" +
                       "• **Use a regra 50-30-20**: 50% necessidades, 30% desejos, 20% poupança";
            }
            else if (perguntaLower.Contains("economizar") || perguntaLower.Contains("economia"))
            {
                return "💡 **Dicas de Economia:**\n\n" +
                       "• **Compare preços** antes de comprar produtos caros\n" +
                       "• **Evite compras por impulso** - faça uma lista antes de sair\n" +
                       "• **Estabeleça metas de economia** mensais realistas\n" +
                       "• **Analise seus padrões** de gastos usando o dashboard\n" +
                       "• **Procure promoções** e descontos nos estabelecimentos que mais frequenta\n" +
                       "• **Considere marcas próprias** para produtos básicos";
            }
            else if (perguntaLower.Contains("orçamento"))
            {
                return "📊 **Criando um Orçamento Eficaz:**\n\n" +
                       "• **Calcule sua renda líquida** mensal\n" +
                       "• **Liste despesas fixas** (aluguel, financiamentos, etc.)\n" +
                       "• **Defina limites para gastos variáveis** (alimentação, lazer)\n" +
                       "• **Reserve pelo menos 10%** para emergências\n" +
                       "• **Use este app** para monitorar se está seguindo o orçamento\n" +
                       "• **Revise mensalmente** e ajuste conforme necessário";
            }
            else if (perguntaLower.Contains("nota") || perguntaLower.Contains("fiscal") || perguntaLower.Contains("nfc"))
            {
                return "📱 **Como usar o App:**\n\n" +
                       "• **Escaneie QR Codes** das suas notas fiscais (NFC-e)\n" +
                       "• **Visualize detalhes** de cada compra: produtos, preços, quantidades\n" +
                       "• **Acompanhe gastos** por estabelecimento e período\n" +
                       "• **Analise padrões** de consumo no dashboard\n" +
                       "• **Receba recomendações** personalizadas baseadas nos seus dados\n\n" +
                       "Vá para a aba 'QR Code' para começar a registrar suas compras!";
            }
            else if (perguntaLower.Contains("categoria") || perguntaLower.Contains("classificar"))
            {
                return "🏷️ **Categorização de Gastos:**\n\n" +
                       "• **Alimentação**: supermercado, restaurantes, delivery\n" +
                       "• **Transporte**: combustível, transporte público, manutenção\n" +
                       "• **Saúde**: farmácia, consultas, exames\n" +
                       "• **Lazer**: cinema, viagens, hobbies\n" +
                       "• **Casa**: limpeza, decoração, utensílios\n" +
                       "• **Vestuário**: roupas, calçados, acessórios\n\n" +
                       "Use as categorias para identificar onde você gasta mais!";
            }
            else
            {
                return "🤖 **Assistente Financeiro Pessoal**\n\n" +
                       "Sou especializado em análise de notas fiscais e gestão financeira pessoal.\n\n" +
                       "**Posso ajudar com:**\n" +
                       "• Análise detalhada das suas compras\n" +
                       "• Dicas de economia personalizadas\n" +
                       "• Controle de gastos e orçamento\n" +
                       "• Identificação de padrões de consumo\n" +
                       "• Recomendações baseadas nos seus dados reais\n\n" +
                       "Como posso ajudá-lo hoje?";
            }
        }

        public void LimparHistorico()
        {
            _conversationHistory.Clear();
            _conversationHistory.Add("System: Você é um assistente especializado em análise de notas fiscais e finanças pessoais. Forneça respostas claras, precisas e úteis sobre gastos, economia e gestão financeira.");
        }
    }
}