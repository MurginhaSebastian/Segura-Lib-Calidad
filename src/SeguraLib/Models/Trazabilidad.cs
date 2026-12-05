namespace SeguraLib.Models
{
    public class Trazabilidad
    {
        public int TrazabilidadId { get; set; }
        public int IncidenteId { get; set; }
        public string? EstadoAnterior { get; set; }
        public string? EstadoNuevo { get; set; }
        public string Accion { get; set; }
        public string? Descripcion { get; set; }
        public DateTime FechaHora { get; set; }

        public Incidente? Incidente { get; set; }
    }
}