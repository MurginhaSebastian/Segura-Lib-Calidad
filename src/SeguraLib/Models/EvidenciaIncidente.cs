namespace SeguraLib.Models
{
    public class EvidenciaIncidente
    {
        public int EvidenciaId { get; set; }
        public int IncidenteId { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string TipoArchivo { get; set; }
        public long? TamanoBytes { get; set; }
        public DateTime FechaCaptura { get; set; }
        
        public Incidente? Incidente { get; set; }
    }
}