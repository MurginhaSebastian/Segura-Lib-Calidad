using Microsoft.EntityFrameworkCore;
using SeguraLib.Models;

namespace SeguraLib.Data
{
    public class SeguraLibContext : DbContext
    {
        public SeguraLibContext(DbContextOptions<SeguraLibContext> options)
            : base(options)
        {
        }

        public DbSet<Zona> Zonas { get; set; }
        public DbSet<TipoIncidente> TiposIncidente { get; set; }
        public DbSet<Denunciante> Denunciantes { get; set; }
        public DbSet<Incidente> Incidentes { get; set; }
        public DbSet<EvidenciaIncidente> EvidenciasIncidente { get; set; }
        public DbSet<Trazabilidad> Trazabilidad { get; set; }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // La clave no sigue la convención (EvidenciaId en vez de EvidenciaIncidenteId)
            mb.Entity<EvidenciaIncidente>().HasKey(e => e.EvidenciaId);

            // Precisión de coordenadas (evita el redondeo a 2 decimales)
            mb.Entity<Incidente>().Property(i => i.Latitud).HasPrecision(10, 8);
            mb.Entity<Incidente>().Property(i => i.Longitud).HasPrecision(11, 8);
            mb.Entity<Zona>().Property(z => z.Latitud).HasPrecision(10, 8);
            mb.Entity<Zona>().Property(z => z.Longitud).HasPrecision(11, 8);
        }
    }
}