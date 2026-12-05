using System.ComponentModel.DataAnnotations;
namespace SeguraLib.Models;

public class IncidenteViewModel
{
    [Required(ErrorMessage = "Seleccione el tipo de incidente")] public int? TipoIncidenteId { get; set; }
    [Required(ErrorMessage = "Seleccione la zona")] public int? ZonaId { get; set; }
    [Required, StringLength(150)] public string Titulo { get; set; } = "";
    [Required, StringLength(2000)] public string Descripcion { get; set; } = "";

    [Required, Range(-90.0, 90.0, ErrorMessage = "La latitud debe estar entre -90 y 90")]
    public decimal? Latitud { get; set; }

    [Required, Range(-180.0, 180.0, ErrorMessage = "La longitud debe estar entre -180 y 180")]
    public decimal? Longitud { get; set; }

    [Required] public DateTime FechaHoraIncidente { get; set; } = DateTime.Now;

    public bool EsAnonimo { get; set; } = true;
    public string? Nombre { get; set; }
    [EmailAddress] public string? Email { get; set; }
    public string? Telefono { get; set; }

    // Fotos capturadas con la cámara (el navegador las adjunta al formulario)
    public List<IFormFile>? Evidencias { get; set; }
}