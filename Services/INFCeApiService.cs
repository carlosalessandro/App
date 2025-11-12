using System.Threading.Tasks;
using NFCeModel = App.Models.NFCe;

namespace App.Services
{
    /// <summary>
    /// Interface para serviço de consulta de NFC-e via API da SEFAZ
    /// </summary>
    public interface INFCeApiService
    {
        /// <summary>
        /// Consulta uma NFC-e na SEFAZ usando a chave de acesso
        /// </summary>
        /// <param name="chaveAcesso">Chave de acesso da NFC-e (44 dígitos)</param>
        /// <returns>Dados da NFC-e ou null se não encontrado</returns>
        Task<NFCeModel?> ConsultarNFCePorChaveAsync(string chaveAcesso);

        /// <summary>
        /// Consulta uma NFC-e na SEFAZ usando URL do QR Code
        /// </summary>
        /// <param name="qrCodeUrl">URL completa do QR Code</param>
        /// <returns>Dados da NFC-e ou null se não encontrado</returns>
        Task<NFCeModel?> ConsultarNFCePorQRCodeAsync(string qrCodeUrl);

        /// <summary>
        /// Extrai a chave de acesso do conteúdo do QR Code
        /// </summary>
        /// <param name="qrCodeContent">Conteúdo do QR Code (URL ou chave)</param>
        /// <returns>Chave de acesso extraída ou null se inválido</returns>
        string? ExtrairChaveAcesso(string qrCodeContent);

        /// <summary>
        /// Baixa o XML da NFC-e diretamente da SEFAZ
        /// </summary>
        /// <param name="chaveAcesso">Chave de acesso da NFC-e</param>
        /// <returns>Conteúdo XML ou null se erro</returns>
        Task<string?> BaixarXMLAsync(string chaveAcesso);

        /// <summary>
        /// Valida se a chave de acesso é válida (formato e dígito verificador)
        /// </summary>
        /// <param name="chaveAcesso">Chave de acesso a ser validada</param>
        /// <returns>True se válida, False caso contrário</returns>
        bool ValidarChaveAcesso(string chaveAcesso);

        /// <summary>
        /// Identifica o estado (UF) pela chave de acesso
        /// </summary>
        /// <param name="chaveAcesso">Chave de acesso da NFC-e</param>
        /// <returns>Código da UF (ex: 35 para SP)</returns>
        string? IdentificarUF(string chaveAcesso);

        /// <summary>
        /// Obtém a URL da SEFAZ do estado específico
        /// </summary>
        /// <param name="uf">Código da UF</param>
        /// <returns>URL da consulta pública do estado</returns>
        string ObterUrlSEFAZ(string uf);

        /// <summary>
        /// Testa a conectividade com a API da SEFAZ
        /// </summary>
        /// <returns>True se conectou com sucesso</returns>
        Task<bool> TestarConexaoAsync();
    }
}
