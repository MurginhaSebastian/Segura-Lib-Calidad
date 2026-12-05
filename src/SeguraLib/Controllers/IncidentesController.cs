using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SeguraLib.Data;
using SeguraLib.Models;
using SeguraLib.Services;

namespace SeguraLib.Controllers;

public class IncidentesController : Controller
{
    private readonly SeguraLibContext _db;
    private readonly IWebHostEnvironment _env;

    public IncidentesController(SeguraLibContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private async Task CargarListas()
    {
        ViewBag.Tipos = new SelectList(
            await _db.TiposIncidente.Where(t => t.Activo).OrderBy(t => t.Nombre).ToListAsync(),
            "TipoIncidenteId", "Nombre");
        ViewBag.Zonas = new SelectList(
            await _db.Zonas.Where(z => z.Activo).OrderBy(z => z.Nombre).ToListAsync(),
            "ZonaId", "Nombre");
    }

    
    private async Task<string> GenerarToken()
    {
        string token;
        do
        {
            token = $"SGL-{DateTime.Now:yyyyMM}-{Random.Shared.Next(0, 1_000_000):D6}";
        }
        while (await _db.Incidentes.AnyAsync(i => i.TokenSeguimiento == token));
        return token;
    }

    public static DateTime RedondearAlMinuto(DateTime fecha) =>
        new(fecha.Year, fecha.Month, fecha.Day, fecha.Hour, fecha.Minute, 0);

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarListas();
        return View(new IncidenteViewModel { FechaHoraIncidente = RedondearAlMinuto(DateTime.Now) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(IncidenteViewModel vm)
    {
        if (!vm.EsAnonimo && string.IsNullOrWhiteSpace(vm.Email) && string.IsNullOrWhiteSpace(vm.Telefono))
            ModelState.AddModelError("", "Si la denuncia no es anónima, ingrese al menos un correo o un teléfono.");

        if (vm.FechaHoraIncidente > DateTime.Now.AddMinutes(5))
            ModelState.AddModelError(nameof(vm.FechaHoraIncidente), "La fecha del incidente no puede ser futura.");

        foreach (var error in EvidenciaValidador.Validar(vm.Evidencias))
            ModelState.AddModelError("", error);

        if (!ModelState.IsValid)
        {
            await CargarListas();
            return View(vm);
        }

        var ahora = DateTime.Now;

        var incidente = new Incidente
        {
            TokenSeguimiento = await GenerarToken(),
            TipoIncidenteId = vm.TipoIncidenteId!.Value,
            ZonaId = vm.ZonaId!.Value,
            Titulo = vm.Titulo,
            Descripcion = vm.Descripcion,
            Latitud = vm.Latitud!.Value,
            Longitud = vm.Longitud!.Value,
            FechaHoraIncidente = vm.FechaHoraIncidente,
            FechaHoraRegistro = ahora,
            Estado = "EnEspera",   // valores válidos: EnEspera, EnRevision, EnAtencion, Resuelto, Rechazado
            Activo = true,
            Denunciante = vm.EsAnonimo
                ? new Denunciante { Nombre = "Anónimo", EsAnonimo = true, FechaRegistro = ahora }
                : new Denunciante { Nombre = vm.Nombre, Email = vm.Email, Telefono = vm.Telefono, EsAnonimo = false, FechaRegistro = ahora },
            Evidencias = new List<EvidenciaIncidente>(),
            Trazabilidad = new List<Trazabilidad>
            {
                new Trazabilidad
                {
                    EstadoNuevo = "EnEspera",
                    Accion = "Registro",
                    Descripcion = vm.EsAnonimo
                        ? "Reporte registrado por ciudadano anónimo."
                        : "Reporte registrado por ciudadano identificado.",
                    FechaHora = ahora
                }
            }
        };

        // Las fotos se guardan en wwwroot/uploads y en la BD solo la ruta
        var carpeta = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(carpeta);

        foreach (var f in vm.Evidencias!)
        {
            var nombreFisico = $"{Guid.NewGuid():N}.jpg";

            await using (var fs = new FileStream(Path.Combine(carpeta, nombreFisico), FileMode.Create))
                await f.CopyToAsync(fs);

            incidente.Evidencias.Add(new EvidenciaIncidente
            {
                NombreArchivo = Path.GetFileName(f.FileName),
                RutaArchivo = "/uploads/" + nombreFisico,
                TipoArchivo = "image/jpeg",
                TamanoBytes = f.Length,
                FechaCaptura = ahora
            });
        }

        _db.Incidentes.Add(incidente);
        await _db.SaveChangesAsync(); // guarda Denunciante, Incidente, Evidencias y Trazabilidad juntos

        return RedirectToAction(nameof(Confirmacion), new { token = incidente.TokenSeguimiento });
    }

    public async Task<IActionResult> Confirmacion(string token)
    {
        var incidente = await _db.Incidentes
            .Include(i => i.TipoIncidente)
            .Include(i => i.Zona)
            .FirstOrDefaultAsync(i => i.TokenSeguimiento == token);

        return incidente == null ? NotFound() : View(incidente);
    }
}