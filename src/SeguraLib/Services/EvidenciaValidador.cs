using Microsoft.AspNetCore.Http;

namespace SeguraLib.Services;

public static class EvidenciaValidador
{
    public const int MinimoFotos = 1;
    public const int MaximoFotos = 5;
    public const long TamanoMaximoBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly string[] ExtensionesPermitidas = { ".jpg", ".jpeg" };
    private static readonly byte[] FirmaJpeg = { 0xFF, 0xD8, 0xFF };

    public static List<string> Validar(IReadOnlyCollection<IFormFile>? archivos)
    {
        var errores = new List<string>();
        var lista = archivos ?? Array.Empty<IFormFile>();

        if (lista.Count < MinimoFotos)
        {
            errores.Add("Debes capturar al menos una foto con la cámara como evidencia.");
            return errores;
        }

        if (lista.Count > MaximoFotos)
            errores.Add($"Solo se permiten hasta {MaximoFotos} fotos por reporte.");

        foreach (var f in lista)
        {
            if (f.Length == 0)
            {
                errores.Add($"La foto '{f.FileName}' está vacía.");
                continue;
            }

            if (f.Length > TamanoMaximoBytes)
            {
                errores.Add($"La foto '{f.FileName}' supera el máximo de 10 MB.");
                continue;
            }

            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            var tipoOk = string.Equals(f.ContentType, "image/jpeg", StringComparison.OrdinalIgnoreCase);

            if (!ExtensionesPermitidas.Contains(ext) || !tipoOk)
            {
                errores.Add($"'{f.FileName}' no es válido: solo se aceptan fotos JPEG capturadas con la cámara.");
                continue;
            }

            if (!TieneFirmaJpeg(f))
                errores.Add($"'{f.FileName}' no es una imagen JPEG real.");
        }

        return errores;
    }

    private static bool TieneFirmaJpeg(IFormFile archivo)
    {
        using var s = archivo.OpenReadStream();
        var buffer = new byte[3];
        var leidos = s.ReadAtLeast(buffer, 3, throwOnEndOfStream: false);
        return leidos == 3 && buffer.SequenceEqual(FirmaJpeg);
    }
}