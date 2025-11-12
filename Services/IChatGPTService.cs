using App.Models;

namespace App.Services
{
    public interface IChatGPTService
    {
        Task<string> ObterRespostaAsync(string pergunta);
        Task<string> AnalisarNotaFiscalAsync(string conteudoNota);
        Task<string> AnalisarNotaFiscalAsync(NFCe nota);
        Task<string> ObterRecomendacoesAsync(List<NFCe> notas);
    }
}