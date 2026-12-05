using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using SeguraLib.Controllers;

namespace SeguraLib.Tests.Integracion;

/// <summary>Representa el POST multipart que envía Crear.cshtml. Cada prueba cambia solo lo que necesita.</summary>
public class FormularioIncidente
{
    public string? TipoIncidenteId { get; set; } = SeguraLibFactory.TipoActivoId.ToString();
    public string? ZonaId { get; set; } = SeguraLibFactory.ZonaActivaId.ToString();
    public string? Titulo { get; set; } = "Robo al paso en la esquina";
    public string? Descripcion { get; set; } = "Me arrebataron el celular cerca del paradero.";
    public string? Latitud { get; set; } = "-8.111600";
    public string? Longitud { get; set; } = "-79.028700";
    public string? FechaHoraIncidente { get; set; } = Fecha(IncidentesController.RedondearAlMinuto(DateTime.Now));
    public bool EsAnonimo { get; set; } = true;
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    public string? Telefono { get; set; }
    public int Fotos { get; set; } = 1;
    public long BytesPorFoto { get; set; } = 2048;

    /// <summary>Formato que envía un input datetime-local.</summary>
    public static string Fecha(DateTime d) => d.ToString("yyyy-MM-ddTHH:mm");

    private static readonly Regex RxAntiforgery =
        new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"", RegexOptions.Compiled);

    /// <summary>GET /Incidentes/Crear para obtener el token antiforgery (la cookie queda en el cliente).</summary>
    public static async Task<string> ObtenerAntiforgery(HttpClient cliente)
    {
        var html = await cliente.GetStringAsync("/Incidentes/Crear");
        return RxAntiforgery.Match(html).Groups[1].Value;
    }

    public MultipartFormDataContent ComoMultipart(string? antiforgery)
    {
        var form = new MultipartFormDataContent();
        void Campo(string nombre, string? valor) { if (valor != null) form.Add(new StringContent(valor), nombre); }

        Campo("__RequestVerificationToken", antiforgery);
        Campo("TipoIncidenteId", TipoIncidenteId);
        Campo("ZonaId", ZonaId);
        Campo("Titulo", Titulo);
        Campo("Descripcion", Descripcion);
        Campo("Latitud", Latitud);
        Campo("Longitud", Longitud);
        Campo("FechaHoraIncidente", FechaHoraIncidente);
        Campo("EsAnonimo", EsAnonimo ? "true" : "false");
        Campo("Nombre", Nombre);
        Campo("Email", Email);
        Campo("Telefono", Telefono);

        for (var i = 1; i <= Fotos; i++)
        {
            var bytes = new byte[BytesPorFoto];
            bytes[0] = 0xFF; bytes[1] = 0xD8; bytes[2] = 0xFF; bytes[3] = 0xE0;
            var archivo = new ByteArrayContent(bytes);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(archivo, "Evidencias", $"evidencia_{i}.jpg");
        }
        return form;
    }

    /// <summary>Hace el flujo real del navegador: GET (antiforgery) + POST /Incidentes/Crear.</summary>
    public async Task<HttpResponseMessage> Enviar(HttpClient cliente)
    {
        var af = await ObtenerAntiforgery(cliente);
        return await cliente.PostAsync("/Incidentes/Crear", ComoMultipart(af));
    }

    public static async Task<string> Html(HttpResponseMessage r) =>
        WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());

    public static string? TokenDe(HttpResponseMessage r)
    {
        var m = Regex.Match(r.Headers.Location?.OriginalString ?? "", @"token=(SGL-\d{6}-\d{6})$");
        return m.Success ? m.Groups[1].Value : null;
    }
}
