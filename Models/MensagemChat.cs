using System.ComponentModel.DataAnnotations;

namespace App.Models
{
    public class MensagemChat
    {
        public string Texto { get; set; } = string.Empty;

        public bool IsUser { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}