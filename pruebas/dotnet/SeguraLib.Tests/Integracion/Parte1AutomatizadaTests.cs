using System.Net;

namespace SeguraLib.Tests.Integracion;

/// <summary>
/// Automatiza casos de la Parte 1 que solo estaban verificados por análisis de código
/// (CP-17, CP-18, CP-19, CP-20, CP-22, CP-25, CP-26, CP-27).
/// </summary>
public class Parte1AutomatizadaTests
{
    [Fact, Trait("CP", "CP-17"), Trait("HU", "HU-06")]
    public async Task CP17_FechaMas10MinRechazada_Mas4MinAceptada()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();

        var r10 = await new FormularioIncidente { FechaHoraIncidente = FormularioIncidente.Fecha(DateTime.Now.AddMinutes(10)) }.Enviar(cliente);
        var r4 = await new FormularioIncidente { FechaHoraIncidente = FormularioIncidente.Fecha(DateTime.Now.AddMinutes(4)) }.Enviar(cliente);

        Assert.Equal(HttpStatusCode.OK, r10.StatusCode);
        Assert.Contains("La fecha del incidente no puede ser futura.", await FormularioIncidente.Html(r10));
        Assert.Equal(HttpStatusCode.Redirect, r4.StatusCode);
        Assert.Equal(1, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-18"), Trait("HU", "HU-04")]
    public async Task CP18_PostSinLatitudNiLongitud_SeRechazaEnServidor()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { Latitud = null, Longitud = null }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-19"), Trait("HU", "HU-01"), Trait("Resultado", "Defecto")]
    public async Task CP19_DEFECTO_ZonaInactivaEnviadaPorPost_SeAcepta()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { ZonaId = SeguraLibFactory.ZonaInactivaId.ToString() }.Enviar(app.Cliente());

        // Esperado: rechazo. Observado: se registra con una zona que no está en el catálogo activo.
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Equal(SeguraLibFactory.ZonaInactivaId, app.ConDb(db => db.Incidentes.Single().ZonaId));
    }

    [Fact, Trait("CP", "CP-20"), Trait("HU", "HU-05"), Trait("Resultado", "Defecto")]
    public async Task CP20_DEFECTO_TelefonoConTexto_SeAceptaComoContacto()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await new FormularioIncidente { EsAnonimo = false, Telefono = "abc-xyz" }.Enviar(app.Cliente());

        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        Assert.Equal("abc-xyz", app.ConDb(db => db.Denunciantes.Single().Telefono));
    }

    [Fact, Trait("CP", "CP-22"), Trait("HU", "HU-02")]
    public async Task CP22_XssEnTitulo_SeMuestraEscapadoEnConfirmacion()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var token = FormularioIncidente.TokenDe(await new FormularioIncidente { Titulo = "<script>alert('xss')</script>" }.Enviar(cliente));

        var crudo = await (await cliente.GetAsync($"/Incidentes/Confirmacion?token={token}")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("<script>alert(", crudo);
        Assert.Contains("&lt;script&gt;", crudo);
    }

    [Fact, Trait("CP", "CP-25"), Trait("HU", "HU-05")]
    public async Task CP25_ModoAnonimo_IgnoraDatosPersonalesEnviados()
    {
        using var app = new SeguraLibFactory().Sembrar();

        await new FormularioIncidente { EsAnonimo = true, Nombre = "Persona de Prueba", Email = "persona@example.invalid", Telefono = "000000002" }.Enviar(app.Cliente());

        var d = app.ConDb(db => db.Denunciantes.Single());
        Assert.True(d.EsAnonimo);
        Assert.Equal("Anónimo", d.Nombre);
        Assert.Null(d.Email);
        Assert.Null(d.Telefono);
        Assert.Equal("Reporte registrado por ciudadano anónimo.", app.ConDb(db => db.Trazabilidad.Single().Descripcion));
    }

    [Fact, Trait("CP", "CP-26"), Trait("HU", "HU-01")]
    public async Task CP26_PostSinTokenAntiforgery_Devuelve400()
    {
        using var app = new SeguraLibFactory().Sembrar();

        var r = await app.Cliente().PostAsync("/Incidentes/Crear", new FormularioIncidente().ComoMultipart(antiforgery: null));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(0, app.ConDb(db => db.Incidentes.Count()));
    }

    [Fact, Trait("CP", "CP-27"), Trait("HU", "HU-02"), Trait("Resultado", "Defecto")]
    public async Task CP27_DEFECTO_EnumeracionDeTokens_NoTieneLimiteDeIntentos()
    {
        using var app = new SeguraLibFactory().Sembrar();
        var cliente = app.Cliente();
        var codigos = new List<HttpStatusCode>();

        for (var i = 0; i < 300; i++)
            codigos.Add((await cliente.GetAsync($"/Incidentes/Confirmacion?token=SGL-{DateTime.Now:yyyyMM}-{i:D6}")).StatusCode);

        // Esperado: HTTP 429 tras N intentos. Observado: 300 respuestas 404 sin bloqueo.
        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, codigos);
        Assert.All(codigos, c => Assert.Equal(HttpStatusCode.NotFound, c));
    }
}
