using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SeguraLib.Data;
using SeguraLib.Models;

namespace SeguraLib.Tests.Integracion;

/// <summary>
/// Levanta la app SeguraLib real (Program.cs, controladores, vistas Razor, antiforgery, model binding)
/// sobre TestServer, cambiando SQL Server por EF Core InMemory y wwwroot por una carpeta temporal
/// para no ensuciar wwwroot/uploads del proyecto.
/// </summary>
public class SeguraLibFactory : WebApplicationFactory<Program>
{
    public const int ZonaInactivaId = 9;
    public const int TipoActivoId = 1;
    public const int ZonaActivaId = 1;

    private readonly string _baseDatos = "SeguraLibTest_" + Guid.NewGuid().ToString("N");
    public string WebRoot { get; } = Path.Combine(Path.GetTempPath(), "SeguraLib.Tests", Guid.NewGuid().ToString("N"));
    public string CarpetaUploads => Path.Combine(WebRoot, "uploads");

    /// <summary>Si es true, SaveChanges lanza una excepción simulando una caída de SQL Server.</summary>
    public bool FallarAlGuardar { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(WebRoot);
        builder.UseEnvironment("Testing");   // usa UseExceptionHandler("/Home/Error") como en producción
        builder.UseWebRoot(WebRoot);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SeguraLibContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SeguraLibContext>>();
            services.RemoveAll<SeguraLibContext>();

            services.AddDbContext<SeguraLibContext>(o =>
            {
                o.UseInMemoryDatabase(_baseDatos);
                if (FallarAlGuardar) o.AddInterceptors(new FallaDeBaseDeDatos());
            });
        });
    }

    /// <summary>Crea el servidor y siembra los catálogos (3 tipos activos + 1 inactivo, 3 zonas activas + 1 inactiva).</summary>
    public SeguraLibFactory Sembrar()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SeguraLibContext>();
        var hoy = DateTime.Now;

        db.TiposIncidente.AddRange(
            new TipoIncidente { TipoIncidenteId = 1, Nombre = "Robo", Activo = true, FechaCreacion = hoy },
            new TipoIncidente { TipoIncidenteId = 2, Nombre = "Asalto", Activo = true, FechaCreacion = hoy },
            new TipoIncidente { TipoIncidenteId = 3, Nombre = "Extorsion", Activo = true, FechaCreacion = hoy },
            new TipoIncidente { TipoIncidenteId = 4, Nombre = "TipoObsoleto", Activo = false, FechaCreacion = hoy });

        db.Zonas.AddRange(
            new Zona { ZonaId = 1, Nombre = "La Esperanza", Latitud = -8.07m, Longitud = -79.05m, Activo = true, FechaCreacion = hoy },
            new Zona { ZonaId = 2, Nombre = "Centro Historico", Latitud = -8.11m, Longitud = -79.03m, Activo = true, FechaCreacion = hoy },
            new Zona { ZonaId = 3, Nombre = "El Porvenir", Latitud = -8.08m, Longitud = -79.00m, Activo = true, FechaCreacion = hoy },
            new Zona { ZonaId = ZonaInactivaId, Nombre = "ZonaCerrada", Latitud = -8.10m, Longitud = -79.02m, Activo = false, FechaCreacion = hoy });

        db.SaveChanges();
        return this;
    }

    public T ConDb<T>(Func<SeguraLibContext, T> consulta)
    {
        using var scope = Services.CreateScope();
        return consulta(scope.ServiceProvider.GetRequiredService<SeguraLibContext>());
    }

    public HttpClient Cliente() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public int ArchivosEnUploads() =>
        Directory.Exists(CarpetaUploads) ? Directory.GetFiles(CarpetaUploads).Length : 0;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(WebRoot, recursive: true); } catch { /* limpieza best-effort */ }
    }

    private sealed class FallaDeBaseDeDatos : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
            => throw new DbUpdateException("Simulación: SQL Server no disponible durante SaveChanges.");
    }
}
