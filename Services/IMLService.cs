using App.Models;

namespace App.Services
{
    public interface IMLService
    {
        Task<string> AnalisarGastosAsync(List<NFCe> notas);
        Task<Dictionary<string, decimal>> PreverGastosFuturosAsync(List<NFCe> notas);
        Task<List<string>> IdentificarPadroesDeGastosAsync(List<NFCe> notas);
    }
}