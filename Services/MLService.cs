using App.Models;
// Comentado temporariamente devido à remoção do pacote Microsoft.ML
// using Microsoft.ML;
// using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace App.Services;

public class MLService : IMLService
{
    // private readonly MLContext _mlContext;
    private readonly IChatGPTService? _chatGPTService;
    private readonly ConfigService _configService;

    public MLService(IChatGPTService? chatGPTService, ConfigService configService)
    {
        // _mlContext = new MLContext(seed: 0);
        _chatGPTService = chatGPTService;
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
    }

    public async Task<string> AnalisarGastosAsync(List<NFCe> notas)
    {
        if (notas == null || !notas.Any())
        {
            return "Não há dados suficientes para análise.";
        }

        try
        {
            // Análise básica de dados
            var analise = new StringBuilder();

            // Análise por estabelecimento
            var gastoPorEstabelecimento = notas
                .Where(n => !string.IsNullOrWhiteSpace(n.Estabelecimento))
                .GroupBy(n => n.Estabelecimento)
                .Select(g => new
                {
                    Estabelecimento = g.Key,
                    Total = g.Sum(n => n.ValorTotal),
                    Quantidade = g.Count()
                })
                .OrderByDescending(g => g.Total)
                .Take(5);

            if (gastoPorEstabelecimento.Any())
            {
                analise.AppendLine("<b>Top 5 Estabelecimentos com Maior Gasto:</b>");
                foreach (var item in gastoPorEstabelecimento)
                {
                    analise.AppendLine($"• {item.Estabelecimento}: R$ {item.Total:F2} ({item.Quantidade} compras)");
                }
                analise.AppendLine();
            }

            // Análise temporal
            var gastoPorMes = notas
                .GroupBy(n => new { n.DataEmissao.Year, n.DataEmissao.Month })
                .Select(g => new
                {
                    Periodo = $"{g.Key.Month:D2}/{g.Key.Year}",
                    Total = g.Sum(n => n.ValorTotal),
                    Quantidade = g.Count()
                })
                .OrderBy(g => g.Periodo)
                .Take(6);

            if (gastoPorMes.Any())
            {
                analise.AppendLine("<b>Evolução de Gastos (últimos 6 meses):</b>");
                foreach (var item in gastoPorMes)
                {
                    analise.AppendLine($"• {item.Periodo}: R$ {item.Total:F2} ({item.Quantidade} compras)");
                }
                analise.AppendLine();
            }

            // Análise por categoria (se disponível)
            if (notas.Any(n => n.Items.Any(i => !string.IsNullOrEmpty(i.Categoria))))
            {
                var gastoPorCategoria = notas
                    .SelectMany(n => n.Items)
                    .Where(i => !string.IsNullOrEmpty(i.Categoria))
                    .GroupBy(i => i.Categoria)
                    .Select(g => new
                    {
                        Categoria = g.Key ?? "Sem categoria",
                        Total = g.Sum(i => i.ValorTotal),
                        Quantidade = g.Count()
                    })
                    .OrderByDescending(g => g.Total)
                    .Take(5);

                analise.AppendLine("<b>Top 5 Categorias de Gastos:</b>");
                foreach (var item in gastoPorCategoria)
                {
                    analise.AppendLine($"• {item.Categoria}: R$ {item.Total:F2} ({item.Quantidade} itens)");
                }
                analise.AppendLine();
            }

            // Usar ML para identificar padrões
            var padroes = await IdentificarPadroesDeGastosAsync(notas);
            if (padroes.Any())
            {
                analise.AppendLine("<b>Padrões Identificados:</b>");
                foreach (var padrao in padroes)
                {
                    analise.AppendLine($"• {padrao}");
                }
                analise.AppendLine();
            }

            // Previsão de gastos futuros
            var enablePredictions = _configService.GetBoolPreference("ML", "EnablePredictions", true);
            if (enablePredictions)
            {
                var previsoes = await PreverGastosFuturosAsync(notas);
                if (previsoes.Any())
                {
                    analise.AppendLine("<b>Previsão de Gastos (próximo mês):</b>");
                    foreach (var previsao in previsoes.Take(3))
                    {
                        analise.AppendLine($"• {previsao.Key}: R$ {previsao.Value:F2}");
                    }
                }
            }

            // Obter recomendações do ChatGPT
            if (_chatGPTService != null)
            {
                try
                {
                    var recomendacoes = await _chatGPTService.ObterRecomendacoesAsync(notas);
                    if (!string.IsNullOrEmpty(recomendacoes))
                    {
                        analise.AppendLine();
                        analise.AppendLine("<b>Recomendações:</b>");
                        analise.AppendLine(recomendacoes);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro ao obter recomendações: {ex.Message}");
                    // Falha ao obter recomendações não deve interromper a análise
                }
            }

            return analise.ToString();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao analisar gastos: {ex}");
            return $"Erro ao analisar dados: {ex.Message}";
        }
    }

    public async Task<Dictionary<string, decimal>> PreverGastosFuturosAsync(List<NFCe> notas)
    {
        var previsoes = new Dictionary<string, decimal>();

        if (notas == null || notas.Count < 5)
        {
            return previsoes;
        }

        await Task.Run(() =>
        {
            try
            {
                // Agrupar por estabelecimento e mês
                var dadosPorEstabelecimento = notas
                    .Where(n => !string.IsNullOrWhiteSpace(n.Estabelecimento))
                    .GroupBy(n => n.Estabelecimento)
                    .Where(g => g.Count() >= 3) // Apenas estabelecimentos com pelo menos 3 compras
                    .Select(g => new
                    {
                        Estabelecimento = g.Key,
                        Compras = g.OrderBy(n => n.DataEmissao)
                            .GroupBy(n => new { n.DataEmissao.Year, n.DataEmissao.Month })
                            .Select(m => new
                            {
                                Data = new DateTime(m.Key.Year, m.Key.Month, 1),
                                Total = m.Sum(n => n.ValorTotal)
                            })
                            .ToList()
                    })
                    .ToList();

                foreach (var estabelecimento in dadosPorEstabelecimento)
                {
                    if (estabelecimento.Compras.Count >= 3)
                    {
                        try
                        {
                            // Código ML comentado temporariamente devido à remoção do pacote Microsoft.ML
                            /*
                            // Criar dados de treinamento
                            var dataView = _mlContext.Data.LoadFromEnumerable(
                                estabelecimento.Compras.Select(c => new GastoMensal
                                {
                                    Mes = c.Data.Month,
                                    Ano = c.Data.Year,
                                    Valor = (float)c.Total
                                }));

                            // Definir pipeline de treinamento
                            var pipeline = _mlContext.Transforms.CopyColumns(outputColumnName: "Label", inputColumnName: "Valor")
                                .Append(_mlContext.Transforms.Concatenate("Features", "Mes", "Ano"))
                                .Append(_mlContext.Regression.Trainers.Sdca());

                            // Treinar modelo
                            var model = pipeline.Fit(dataView);

                            // Preparar dados para previsão
                            var ultimaData = estabelecimento.Compras.Max(c => c.Data);
                            var proximoMes = ultimaData.AddMonths(1);

                            // Fazer previsão
                            var predictor = _mlContext.Model.CreatePredictionEngine<GastoMensal, GastoPrevisao>(model);
                            var previsao = predictor.Predict(new GastoMensal
                            {
                                Mes = proximoMes.Month,
                                Ano = proximoMes.Year
                            });
                            */
                            
                            // Valor temporário para substituir a previsão ML
                            var ultimaData = estabelecimento.Compras.Max(c => c.Data);
                            var proximoMes = ultimaData.AddMonths(1);
                            var previsao = new GastoPrevisao { ValorPrevisto = 0 };

                            // Adicionar à lista de previsões
                            if (previsao.ValorPrevisto > 0)
                            {
                                previsoes.Add(estabelecimento.Estabelecimento, (decimal)previsao.ValorPrevisto);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Erro ao prever gastos para {estabelecimento.Estabelecimento}: {ex.Message}");
                            // Continuar com próximo estabelecimento
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao prever gastos futuros: {ex}");
            }
        });

        return previsoes.OrderByDescending(p => p.Value).ToDictionary(p => p.Key, p => p.Value);
    }

    public async Task<List<string>> IdentificarPadroesDeGastosAsync(List<NFCe> notas)
    {
        var padroes = new List<string>();

        if (notas == null || notas.Count < 5)
        {
            return padroes;
        }

        await Task.Run(() =>
        {
            try
            {
                // Identificar compras frequentes
                var comprasFrequentes = notas
                    .Where(n => !string.IsNullOrWhiteSpace(n.Estabelecimento))
                    .GroupBy(n => n.Estabelecimento)
                    .Where(g => g.Count() >= 3)
                    .Select(g => new
                    {
                        Estabelecimento = g.Key,
                        Quantidade = g.Count(),
                        MediaValor = g.Average(n => n.ValorTotal),
                        Intervalo = (g.Max(n => n.DataEmissao) - g.Min(n => n.DataEmissao)).TotalDays / Math.Max(1, g.Count() - 1)
                    })
                    .Where(g => g.Intervalo > 0 && g.Intervalo < 30) // Compras com certa regularidade
                    .OrderBy(g => g.Intervalo)
                    .Take(3)
                    .ToList();

                foreach (var compra in comprasFrequentes)
                {
                    int diasArredondados = (int)Math.Round(compra.Intervalo);
                    padroes.Add($"Você visita {compra.Estabelecimento} aproximadamente a cada {diasArredondados} dias, gastando em média R$ {compra.MediaValor:F2}");
                }

                // Identificar dias da semana com mais gastos
                var gastosPorDiaSemana = notas
                    .GroupBy(n => n.DataEmissao.DayOfWeek)
                    .Select(g => new
                    {
                        DiaSemana = g.Key,
                        Total = g.Sum(n => n.ValorTotal),
                        Quantidade = g.Count()
                    })
                    .OrderByDescending(g => g.Total)
                    .FirstOrDefault();

                if (gastosPorDiaSemana != null)
                {
                    string diaSemanaPortugues = gastosPorDiaSemana.DiaSemana switch
                    {
                        DayOfWeek.Sunday => "domingo",
                        DayOfWeek.Monday => "segunda-feira",
                        DayOfWeek.Tuesday => "terça-feira",
                        DayOfWeek.Wednesday => "quarta-feira",
                        DayOfWeek.Thursday => "quinta-feira",
                        DayOfWeek.Friday => "sexta-feira",
                        DayOfWeek.Saturday => "sábado",
                        _ => "dia desconhecido"
                    };

                    padroes.Add($"Você gasta mais às {diaSemanaPortugues}s (R$ {gastosPorDiaSemana.Total:F2} em {gastosPorDiaSemana.Quantidade} compras)");
                }

                // Identificar horários com mais gastos
                var gastosPorHora = notas
                    .GroupBy(n => n.DataEmissao.Hour)
                    .Select(g => new
                    {
                        Hora = g.Key,
                        Total = g.Sum(n => n.ValorTotal),
                        Quantidade = g.Count()
                    })
                    .OrderByDescending(g => g.Quantidade)
                    .FirstOrDefault();

                if (gastosPorHora != null)
                {
                    string periodoCompra = gastosPorHora.Hora switch
                    {
                        >= 5 and < 12 => "manhã",
                        >= 12 and < 18 => "tarde",
                        _ => "noite"
                    };

                    padroes.Add($"Você faz mais compras no período da {periodoCompra} (por volta das {gastosPorHora.Hora}h)");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao identificar padrões: {ex}");
            }
        });

        return padroes;
    }

    // Classes para ML
    private class GastoMensal
    {
        public float Valor { get; set; }
        public float Mes { get; set; }
        public float Ano { get; set; }
    }

    private class GastoPrevisao
    {
        // [ColumnName("Score")] - Comentado temporariamente
        public float ValorPrevisto { get; set; }
    }
}