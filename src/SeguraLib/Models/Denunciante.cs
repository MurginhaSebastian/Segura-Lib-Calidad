namespace SeguraLib.Models
{
    public class Denunciante
    {
        public int DenuncianteId { get; set; }
        public string? Nombre { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public bool EsAnonimo { get; set; }
        public DateTime FechaRegistro { get; set; }
    }
}