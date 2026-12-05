using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SeguraLib.Controllers;

namespace SeguraLib.Tests.Integracion;

/// <summary>
/// Parte 2 — CP-29 a CP-50. Pruebas de integración HTTP sobre la app real (TestServer + EF Core InMemory).
/// Las pruebas con prefijo DEFECTO verifican el comportamiento OBSERVADO que difiere del esperado,
/// para que la suite siga en verde y documente el hallazgo; el Excel las registra como "No pasó".
/// </summary>
public class IncidentesEndpointsTests
{
    private const string MsgFechaFutura = "La fecha del incidente no puede ser futura.";

    private static (int inc, int den, int evi, int tra) Conteos(SeguraLibFactory app) => app.ConDb(db =>
        (db.Incidentes.Count(), db.Denunciantes.Count(), db.EvidenciasIncidente.Count(), db.Trazabilidad.Count()));

    // ===================== HU-06 =====================

    [Fact, Trait("CP", "CP-29"), Trait("HU", "HU-06")]
    public async Task CP29_GetCrear_PrecargaFechaActualRedondeadaAlMinuto()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var antes = IncidentesController.RedondearAlMinuto(DateTime.Now);

        var r = await app.Cliente().GetAsync("/Incidentes/Crear");
        var html = await FormularioIncidente.Html(r);
        var despues = DateTime.Now;

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var valor = Regex.Match(html, "id=\"FechaHoraIncidente\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*id=\"FechaHoraIncidente\"");
        Assert.True(valor.Success, "No se encontró el input FechaHoraIncidente");
        var fecha = DateTime.Parse(valor.Groups[1].Success ? valor.Groups[1].Value : valor.Groups[2].Value);
        Assert.Equal(0, fecha.Second);
        Assert.Equal(0, fecha.Millisecond);
        Assert.InRange(fecha, antes, despues);
    }

    [Fact, Trait("CP", "CP-31"), Trait("HU", "HU-06")]
    public async Task CP31_LimiteExacto_Mas5MinAceptado_Mas6MinRechazado()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var base0 = IncidentesController.RedondearAlMinuto(DateTime.Now);

        var r5 = await new FormularioIncidente { FechaHoraIncidente = FormularioIncidente.Fecha(base0.AddMinutes(5)) }.Enviar(cliente);
        var r6 = await new FormularioIncidente { FechaHoraIncidente = FormularioIncidente.Fecha(base0.AddMinutes(6)) }.Enviar(cliente);

        Assert.Equal(HttpStatusCode.Redirect, r5.StatusCode);
        Assert.Equal(HttpStatusCode.OK, r6.StatusCode);
        Assert.Contains(MsgFechaFutura, await FormularioIncidente.Html(r6));
        Assert.Equal(1, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-32"), Trait("HU", "HU-06")]
    public async Task CP32_FechaFutura_NoDejaRegistros_YConservaDatosDelFormulario()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var form = new FormularioIncidente
        {
            Titulo = "Titulo que debe conservarse",
            FechaHoraIncidente = FormularioIncidente.Fecha(DateTime.Now.AddDays(1))
        };

        var r = await form.Enviar(app.Cliente());
        var html = await FormularioIncidente.Html(r);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains(MsgFechaFutura, html);
        Assert.Contains("value=\"Titulo que debe conservarse\"", html);
        Assert.Equal((0, 0, 0, 0), Conteos(app));
        Assert.Equal(0, app.ArchivosEnUploads());
    }

    [Fact, Trait("CP", "CP-33"), Trait("HU", "HU-06")]
    public async Task CP33_FechaPasada_SeGuardaTalCual_YRegistroUsaHoraDelServidor()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var ayer = DateTime.Today.AddDays(-1).AddHours(8).AddMinutes(15);
        var antes = DateTime.Now;

        var r = await new FormularioIncidente { FechaHoraIncidente = FormularioIncidente.Fecha(ayer) }.Enviar(app.Cliente());
        var despues = DateTime.Now;

        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var inc = app.ConDb(db => db.Incidentes.Single());
        Assert.Equal(ayer, inc.FechaHoraIncidente);
        Assert.InRange(inc.FechaHoraRegistro, antes, despues);
    }

    [Theory, Trait("CP", "CP-48"), Trait("HU", "HU-06")]
    [InlineData("abc")]
    [InlineData("2026-13-45T25:99")]
    [InlineData("")]
    public async Task CP48_FechaConFormatoInvalido_RechazoControladoSinError500(string fecha)
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { FechaHoraIncidente = fecha }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Registrar incidente", await FormularioIncidente.Html(r));
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-49"), Trait("HU", "HU-06"), Trait("Resultado", "Defecto")]
    public async Task CP49_DEFECTO_FechaDelAnio1900_SeAceptaSinLimiteInferior()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { FechaHoraIncidente = "1900-01-01T10:00" }.Enviar(app.Cliente());

        // Esperado: rechazo por fecha inconsistente. Observado: se registra.
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Equal(new DateTime(1900, 1, 1, 10, 0, 0), app.ConDb(db => db.Incidentes.Single().FechaHoraIncidente));
    }

    // ===================== HU-07 =====================

    [Fact, Trait("CP", "CP-34"), Trait("HU", "HU-07")]
    public async Task CP34_PostValido_Redirige302AConfirmacionConTokenDelMesActual()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente().Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var location = r.Headers.Location!.OriginalString;
        Assert.Matches($@"^/Incidentes/Confirmacion\?token=SGL-{DateTime.Now:yyyyMM}-\d{{6}}$", location);
        Assert.Equal(FormularioIncidente.TokenDe(r), app.ConDb(db => db.Incidentes.Single().TokenSeguimiento));
    }

    [Fact, Trait("CP", "CP-35"), Trait("HU", "HU-07")]
    public async Task CP35_VeinteRegistrosConsecutivos_GeneranTokensUnicos()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var af = await FormularioIncidente.ObtenerAntiforgery(cliente);

        for (var i = 0; i < 20; i++)
        {
            var r = await cliente.PostAsync("/Incidentes/Crear", new FormularioIncidente { Titulo = $"Reporte {i}" }.ComoMultipart(af));
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        }

        var tokens = app.ConDb(db => db.Incidentes.Select(i => i.TokenSeguimiento).ToList());
        Assert.Equal(20, tokens.Count);
        Assert.Equal(20, tokens.Distinct().Count());
        Assert.All(tokens, t => Assert.Matches(@"^SGL-\d{6}-\d{6}$", t));
    }

    [Fact, Trait("CP", "CP-36"), Trait("HU", "HU-07")]
    public async Task CP36_Confirmacion_MuestraTokenBotonCopiarYAdvertencia()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var token = FormularioIncidente.TokenDe(await new FormularioIncidente { TipoIncidenteId = "3", ZonaId = "2" }.Enviar(cliente));

        var r = await cliente.GetAsync($"/Incidentes/Confirmacion?token={token}");
        var html = await FormularioIncidente.Html(r);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Matches($"id=\"token\">{token}</h2>", html);
        Assert.Contains("id=\"btnCopiar\"", html);
        Assert.Contains("Copiar código", html);
        Assert.Contains("Guárdalo:", html);
        Assert.Contains("Extorsion", html);          // tipo
        Assert.Contains("Centro Historico", html);   // zona
        Assert.Contains("EnEspera", html);           // estado
    }

    // ===================== HU-08 =====================

    [Fact, Trait("CP", "CP-37"), Trait("HU", "HU-08")]
    public async Task CP37_Registro_CreaTrazabilidadInicialConDatosCorrectos()
    {
        using var app = new SeguraLibFactory().Sembrar();

        await new FormularioIncidente().Enviar(app.Cliente());

        var (inc, tra) = app.ConDb(db => (db.Incidentes.Single(), db.Trazabilidad.ToList()));
        var t = Assert.Single(tra);
        Assert.Equal(inc.IncidenteId, t.IncidenteId);
        Assert.Equal("Registro", t.Accion);
        Assert.Equal("EnEspera", t.EstadoNuevo);
        Assert.Null(t.EstadoAnterior);
        Assert.Equal(inc.FechaHoraRegistro, t.FechaHora);
        Assert.Equal("EnEspera", inc.Estado);
        Assert.True(inc.Activo);
    }

    [Fact, Trait("CP", "CP-38"), Trait("HU", "HU-08")]
    public async Task CP38_DescripcionDeTrazabilidad_DiferenciaAnonimoDeIdentificado()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();

        var tAnon = FormularioIncidente.TokenDe(await new FormularioIncidente { EsAnonimo = true }.Enviar(cliente));
        var tIdent = FormularioIncidente.TokenDe(await new FormularioIncidente
            { EsAnonimo = false, Nombre = "Persona de Prueba", Email = "persona@example.invalid" }.Enviar(cliente));

        string Desc(string? tok) => app.ConDb(db => db.Trazabilidad
            .Where(t => t.Incidente!.TokenSeguimiento == tok).Select(t => t.Descripcion).Single())!;

        Assert.Equal("Reporte registrado por ciudadano anónimo.", Desc(tAnon));
        Assert.Equal("Reporte registrado por ciudadano identificado.", Desc(tIdent));
    }

    [Fact, Trait("CP", "CP-39"), Trait("HU", "HU-08")]
    public async Task CP39_RegistroRechazado_NoDejaRegistrosParcialesNiArchivos()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { EsAnonimo = false, Fotos = 3 }.Enviar(app.Cliente()); // sin contacto

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal((0, 0, 0, 0), Conteos(app));
        Assert.Equal(0, app.ArchivosEnUploads());
    }

    [Fact, Trait("CP", "CP-47"), Trait("HU", "HU-08"), Trait("Resultado", "Defecto")]
    public async Task CP47_DEFECTO_FallaDeBdEnSaveChanges_Responde500PeroDejaFotosHuerfanas()
    {
        using var app = new SeguraLibFactory { FallarAlGuardar = true }.Sembrar();

        var r = await new FormularioIncidente { Fotos = 2 }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode);   // manejado por /Home/Error
        Assert.Contains("Error", await FormularioIncidente.Html(r));
        Assert.Equal((0, 0, 0, 0), Conteos(app));                         // BD sin registros parciales
        // Esperado: 0 archivos (rollback también en disco). Observado: las fotos quedan huérfanas.
        Assert.Equal(2, app.ArchivosEnUploads());
    }

    [Fact, Trait("CP", "CP-50"), Trait("HU", "HU-08")]
    public async Task CP50_ConsultarConfirmacionVariasVeces_NoModificaEstadoNiTrazabilidad()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var token = FormularioIncidente.TokenDe(await new FormularioIncidente().Enviar(cliente));

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync($"/Incidentes/Confirmacion?token={token}")).StatusCode);

        Assert.Equal(1, app.ConDb(db => db.Trazabilidad.Count()));
        Assert.Equal("EnEspera", app.ConDb(db => db.Incidentes.Single().Estado));
    }

    // ===================== HU-01 / HU-02 / HU-03 / HU-04 / HU-05 =====================

    [Fact, Trait("CP", "CP-30"), Trait("HU", "HU-01")]
    public async Task CP30_GetCrear_ListaSoloCatalogosActivosEnOrdenAlfabetico()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var html = await FormularioIncidente.Html(await app.Cliente().GetAsync("/Incidentes/Crear"));

        Assert.DoesNotContain("TipoObsoleto", html);
        Assert.DoesNotContain("ZonaCerrada", html);
        Assert.True(html.IndexOf(">Asalto<") < html.IndexOf(">Extorsion<") && html.IndexOf(">Extorsion<") < html.IndexOf(">Robo<"));
        Assert.True(html.IndexOf(">Centro Historico<") < html.IndexOf(">El Porvenir<") && html.IndexOf(">El Porvenir<") < html.IndexOf(">La Esperanza<"));
    }

    [Fact, Trait("CP", "CP-40"), Trait("HU", "HU-03")]
    public async Task CP40_TresFotos_SePersistenEnBdYEnDiscoConNombreGuid()
    {
        using var app = new SeguraLibFactory().Sembrar();

        await new FormularioIncidente { Fotos = 3, BytesPorFoto = 4096 }.Enviar(app.Cliente());

        var evidencias = app.ConDb(db => db.EvidenciasIncidente.OrderBy(e => e.NombreArchivo).ToList());
        Assert.Equal(3, evidencias.Count);
        Assert.Equal(new[] { "evidencia_1.jpg", "evidencia_2.jpg", "evidencia_3.jpg" }, evidencias.Select(e => e.NombreArchivo));
        Assert.All(evidencias, e =>
        {
            Assert.Matches(@"^/uploads/[0-9a-f]{32}\.jpg$", e.RutaArchivo);
            Assert.Equal("image/jpeg", e.TipoArchivo);
            Assert.Equal(4096, e.TamanoBytes);
            var fisico = Path.Combine(app.WebRoot, e.RutaArchivo.TrimStart('/'));
            Assert.True(File.Exists(fisico));
            Assert.Equal(4096, new FileInfo(fisico).Length);
        });
    }

    [Fact, Trait("CP", "CP-41"), Trait("HU", "HU-03")]
    public async Task CP41_PostSinFotos_SaltandoElJavaScript_SeRechazaEnServidor()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { Fotos = 0 }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Debes capturar al menos una foto con la cámara como evidencia.", await FormularioIncidente.Html(r));
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-42"), Trait("HU", "HU-02")]
    public async Task CP42_ConfirmacionSinParametroToken_Devuelve404()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        await new FormularioIncidente().Enviar(cliente);   // existe al menos 1 incidente

        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/Incidentes/Confirmacion")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/Incidentes/Confirmacion?token=")).StatusCode);
    }

    [Fact, Trait("CP", "CP-43"), Trait("HU", "HU-05")]
    public async Task CP43_DenunciaIdentificadaConSoloCorreo_PersisteDatosDeContacto()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { EsAnonimo = false, Nombre = "Persona de Prueba", Email = "persona@example.invalid" }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var d = app.ConDb(db => db.Denunciantes.Single());
        Assert.False(d.EsAnonimo);
        Assert.Equal("Persona de Prueba", d.Nombre);
        Assert.Equal("persona@example.invalid", d.Email);
        Assert.Null(d.Telefono);
        Assert.Equal(d.DenuncianteId, app.ConDb(db => db.Incidentes.Single().DenuncianteId));
    }

    [Theory, Trait("CP", "CP-44"), Trait("HU", "HU-05")]
    [InlineData("correo@")]
    [InlineData("@example.invalid")]
    [InlineData("sin-arroba")]
    public async Task CP44_CorreoConFormatoInvalido_SeRechaza(string email)
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { EsAnonimo = false, Email = email }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Theory, Trait("CP", "CP-45"), Trait("HU", "HU-04")]
    [InlineData("abc", "xyz")]
    [InlineData("-8.1116", "")]
    [InlineData("-95.5", "-79.0287")]
    public async Task CP45_CoordenadasManipuladasPorPost_SeRechazan(string lat, string lng)
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { Latitud = lat, Longitud = lng }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-46"), Trait("HU", "HU-02")]
    public async Task CP46_ConfirmacionDeDenunciaIdentificada_NoExponeDatosDeContacto()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var token = FormularioIncidente.TokenDe(await new FormularioIncidente
            { EsAnonimo = false, Nombre = "Persona de Prueba", Email = "persona@example.invalid", Telefono = "000000001" }.Enviar(cliente));

        var html = await FormularioIncidente.Html(await cliente.GetAsync($"/Incidentes/Confirmacion?token={token}"));

        Assert.Contains(token!, html);
        Assert.DoesNotContain("Persona de Prueba", html);
        Assert.DoesNotContain("persona@example.invalid", html);
        Assert.DoesNotContain("000000001", html);
    }
}
