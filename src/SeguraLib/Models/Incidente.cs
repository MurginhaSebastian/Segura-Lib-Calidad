namespace SeguraLib.Models
{
    public class Incidente
    {
        public int IncidenteId { get; set; }
        public string TokenSeguimiento { get; set; }
        public int TipoIncidenteId { get; set; }
        public int? DenuncianteId { get; set; }
        public int ZonaId { get; set; }
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public DateTime FechaHoraIncidente { get; set; }
        public DateTime FechaHoraRegistro { get; set; }
        public string Estado { get; set; }
        public bool Activo { get; set; }
        
        public TipoIncidente? TipoIncidente { get; set; }
        public Denunciante? Denunciante { get; set; }
        public Zona? Zona { get; set; }
        public ICollection<EvidenciaIncidente>? Evidencias { get; set; }
        public ICollection<Trazabilidad>? Trazabilidad { get; set; }
    }
}