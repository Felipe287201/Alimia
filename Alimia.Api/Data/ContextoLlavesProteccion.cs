using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Data;

/// <summary>
/// Guarda en la base las llaves de Data Protection (cifran la app autenticadora y las cookies de sesión).
/// En el hosting la app no puede escribir en su carpeta y sin esto las llaves vivían solo en memoria:
/// cada reinicio de IIS creaba llaves nuevas y dejaba sin descifrar lo guardado. Ver llaves_proteccion.sql.
/// Va aparte de AlimiaDbContext porque las llaves son de todo Alimia, no de una empresa.
/// </summary>
public class ContextoLlavesProteccion(DbContextOptions<ContextoLlavesProteccion> opciones)
    : DbContext(opciones), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DataProtectionKey>(entidad =>
        {
            entidad.ToTable("LlavesProteccion");
            entidad.Property(l => l.FriendlyName).HasColumnName("Nombre");
        });
    }
}
