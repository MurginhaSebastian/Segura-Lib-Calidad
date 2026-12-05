using Microsoft.AspNetCore.Http;

namespace SeguraLib.Tests;

/// <summary>Fabrica IFormFile en memoria para simular las fotos que envía el navegador.</summary>
internal static class FotoFalsa
{
    public static readonly byte[] FirmaJpeg = { 0xFF, 0xD8, 0xFF, 0xE0 };
    public static readonly byte[] FirmaPng = { 0x89, 0x50, 0x4E, 0x47 };

    public static IFormFile Jpeg(string nombre = "evidencia_20261202.jpg", long tamano = 250 * 1024)
        => Crear(nombre, "image/jpeg", FirmaJpeg, tamano);

    public static IFormFile Crear(string nombre, string contentType, byte[] cabecera, long tamano)
    {
        var contenido = new byte[tamano];
        Array.Copy(cabecera, contenido, Math.Min(cabecera.Length, contenido.Length));

        return new FormFile(new MemoryStream(contenido), 0, tamano, "Evidencias", nombre)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    public static List<IFormFile> Varias(int cantidad)
        => Enumerable.Range(1, cantidad).Select(i => Jpeg($"evidencia_{i}.jpg")).ToList();
}
