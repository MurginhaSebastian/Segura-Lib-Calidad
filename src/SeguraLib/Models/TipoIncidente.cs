namespace SeguraLib.Models
{
    public class TipoIncidente
    {
        public int TipoIncidenteId { get; set; }
        public string Nombre { get; set; }
        public string? Descripcion { get; set; }
        public string? Icono { get; set; }
        public string? Color { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
    }
}