using System.Linq.Expressions;
using Alimia.Api.Excepciones;
using Alimia.Api.Models;
using Alimia.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Alimia.Api.Data;

/// <summary>
/// Cada consulta trae solo las filas de la empresa de la sesión (filtro automático) y cada fila nueva se guarda con
/// ella; tocar una fila de otra empresa es un error. SQL Server repite la barrera con Seguridad por filas.
/// </summary>
public class AlimiaDbContext : DbContext
{
    private readonly ContextoEmpresa _empresa;

    public AlimiaDbContext(DbContextOptions<AlimiaDbContext> options, ContextoEmpresa empresa) : base(options)
    {
        _empresa = empresa;
    }

    /// <summary>Los filtros la leen en cada consulta: si el ingreso fija la empresa a mitad de la petición, se respeta.</summary>
    public int? EmpresaActual => _empresa.EmpresaId;

    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<EmpresaModulo> EmpresasModulos => Set<EmpresaModulo>();
    public DbSet<CedulaIngreso> CedulasIngreso => Set<CedulaIngreso>();

    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Cargo> Cargos => Set<Cargo>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<ColorPrenda> ColoresPrenda => Set<ColorPrenda>();
    public DbSet<MetaVenta> MetasVenta => Set<MetaVenta>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<ProductoProveedor> ProductosProveedores => Set<ProductoProveedor>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<Referencia> Referencias => Set<Referencia>();
    public DbSet<RecetaInsumo> RecetasInsumos => Set<RecetaInsumo>();
    public DbSet<PlanProduccion> PlanesProduccion => Set<PlanProduccion>();
    public DbSet<PlanProduccionReferencia> PlanesProduccionReferencias => Set<PlanProduccionReferencia>();
    public DbSet<MovimientoReferencia> MovimientosReferencias => Set<MovimientoReferencia>();
    public DbSet<ListaPrecio> ListasPrecios => Set<ListaPrecio>();
    public DbSet<PrecioEspecial> PreciosEspeciales => Set<PrecioEspecial>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<VentaReferencia> VentasReferencias => Set<VentaReferencia>();
    public DbSet<VentaProducto> VentasProductos => Set<VentaProducto>();
    public DbSet<PlanillaRuta> PlanillasRuta => Set<PlanillaRuta>();
    public DbSet<PlanillaRutaReferencia> PlanillasRutaReferencias => Set<PlanillaRutaReferencia>();
    public DbSet<Caja> Cajas => Set<Caja>();
    public DbSet<CategoriaCaja> CategoriasCaja => Set<CategoriaCaja>();
    public DbSet<MovimientoCaja> MovimientosCaja => Set<MovimientoCaja>();
    public DbSet<CuadreCaja> CuadresCaja => Set<CuadreCaja>();
    public DbSet<CierreCaja> CierresCaja => Set<CierreCaja>();
    public DbSet<BaseCaja> BasesCaja => Set<BaseCaja>();
    public DbSet<ComisionVendedor> ComisionesVendedores => Set<ComisionVendedor>();
    public DbSet<LiquidacionComision> LiquidacionesComision => Set<LiquidacionComision>();
    public DbSet<UsuarioPasskey> UsuarioPasskeys => Set<UsuarioPasskey>();
    public DbSet<AuditoriaAcceso> AuditoriaAccesos => Set<AuditoriaAcceso>();
    public DbSet<SolicitudReinicioAuth> SolicitudesReinicioAuth => Set<SolicitudReinicioAuth>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<ConfiguracionSistema> ConfiguracionSistema => Set<ConfiguracionSistema>();
    public DbSet<TemporadaLogin> TemporadasLogin => Set<TemporadaLogin>();
    public DbSet<ProductoImagen> ProductoImagenes => Set<ProductoImagen>();
    public DbSet<RegistroAsistencia> RegistrosAsistencia => Set<RegistroAsistencia>();
    public DbSet<FotoAsistencia> FotosAsistencia => Set<FotoAsistencia>();
    public DbSet<PuntoMarcacion> PuntosMarcacion => Set<PuntoMarcacion>();
    public DbSet<AreaTrabajo> AreasTrabajo => Set<AreaTrabajo>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<RolModulo> RolesModulos => Set<RolModulo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Empresa>(entidad =>
        {
            entidad.ToTable("Empresas");
            entidad.Property(e => e.TipoSistema).HasConversion<string>().HasMaxLength(10);
            entidad.Property(e => e.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<EmpresaModulo>(entidad =>
        {
            entidad.ToTable("EmpresasModulos");
            entidad.HasKey(m => new { m.EmpresaId, m.Modulo });
        });

        modelBuilder.Entity<CedulaIngreso>(entidad =>
        {
            entidad.ToTable("CedulasIngreso");
            entidad.HasKey(c => c.Cedula);
        });

        modelBuilder.Entity<Rol>().ToTable("Roles");

        modelBuilder.Entity<Cargo>(entidad =>
        {
            entidad.ToTable("Cargos");
            entidad.HasOne(c => c.RolSugerido)
                   .WithMany()
                   .HasForeignKey(c => c.RolSugeridoId);
        });

        modelBuilder.Entity<Categoria>().ToTable("Categorias");
        modelBuilder.Entity<ColorPrenda>().ToTable("ColoresPrenda");
        modelBuilder.Entity<MetaVenta>(entidad =>
        {
            entidad.ToTable("MetasVenta");
            entidad.Property(m => m.Seccion).HasConversion<string>().HasMaxLength(12);
            // Al guardar se borran las de antes y se crean las nuevas: con el único, EF borra primero.
            entidad.HasIndex(m => new { m.EmpresaId, m.Seccion, m.Prendas }).IsUnique();
            entidad.Property(m => m.Valor).HasPrecision(12, 2);
        });
        modelBuilder.Entity<UnidadMedida>().ToTable("UnidadesMedida");

        modelBuilder.Entity<Usuario>(entidad =>
        {
            // El disparador mantiene CedulasIngreso (EF no puede usar OUTPUT en una tabla con disparadores).
            entidad.ToTable("Usuarios", tabla => tabla.HasTrigger("TR_Usuarios_CedulasIngreso"));
            entidad.Property(u => u.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.Property(u => u.Ingreso).HasConversion<string>().HasMaxLength(12);
            entidad.HasOne(u => u.Cargo).WithMany(c => c.Usuarios).HasForeignKey(u => u.CargoId);
            entidad.HasOne(u => u.Rol).WithMany(r => r.Usuarios).HasForeignKey(u => u.RolId);
            entidad.HasOne(u => u.AreaTrabajo).WithMany().HasForeignKey(u => u.AreaTrabajoId);
        });

        modelBuilder.Entity<AreaTrabajo>(entidad =>
        {
            entidad.ToTable("AreasTrabajo");
            entidad.HasOne(a => a.Sede).WithMany().HasForeignKey(a => a.SedeId);
        });
        modelBuilder.Entity<Sede>().ToTable("Sedes");
        modelBuilder.Entity<RolModulo>(entidad =>
        {
            entidad.ToTable("RolesModulos");
            entidad.HasKey(rm => new { rm.RolId, rm.Modulo });
            entidad.HasOne(rm => rm.Rol).WithMany(r => r.Modulos).HasForeignKey(rm => rm.RolId);
        });

        modelBuilder.Entity<Proveedor>().ToTable("Proveedores");

        modelBuilder.Entity<Producto>(entidad =>
        {
            entidad.ToTable("Productos");
            entidad.Property(p => p.Talla).HasMaxLength(Tallas.Maxima);
            entidad.Property(p => p.Color).HasMaxLength(Colores.Maximo);
            entidad.Property(p => p.Seccion).HasConversion<string>().HasMaxLength(12);
            entidad.Property(p => p.PrecioCompra).HasPrecision(12, 2);
            entidad.Property(p => p.PrecioVenta).HasPrecision(12, 2);
            // Si dos personas mueven las mismas existencias a la vez, la segunda no se guarda (ver Existencias).
            entidad.Property(p => p.StockActual).HasPrecision(12, 2).IsConcurrencyToken();
            entidad.Property(p => p.StockMinimo).HasPrecision(12, 2);
            entidad.Property(p => p.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<ProductoProveedor>(entidad =>
        {
            entidad.ToTable("ProductosProveedores");
            entidad.HasKey(pp => new { pp.ProductoId, pp.ProveedorId });
            entidad.HasOne(pp => pp.Producto).WithMany(p => p.ProductosProveedores).HasForeignKey(pp => pp.ProductoId);
            entidad.HasOne(pp => pp.Proveedor).WithMany(pr => pr.ProductosProveedores).HasForeignKey(pp => pp.ProveedorId);
            entidad.HasOne(pp => pp.UnidadCompra).WithMany().HasForeignKey(pp => pp.UnidadCompraId);
            entidad.Property(pp => pp.FactorCompra).HasPrecision(12, 4);
            entidad.Property(pp => pp.PrecioCompra).HasPrecision(12, 2);
            entidad.Property(pp => pp.FechaActualizacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<Pedido>(entidad =>
        {
            entidad.ToTable("Pedidos");
            entidad.Property(p => p.Cantidad).HasPrecision(12, 2);
            entidad.Property(p => p.ValorTotal).HasPrecision(12, 2);
            entidad.Property(p => p.FactorCompra).HasPrecision(12, 4);
            entidad.Property(p => p.CantidadCompra).HasPrecision(12, 2);
            entidad.Property(p => p.PrecioUnitario).HasPrecision(12, 2);
            entidad.HasOne(p => p.UnidadCompra).WithMany().HasForeignKey(p => p.UnidadCompraId);
            entidad.Property(p => p.Estado).HasConversion<string>().HasMaxLength(20);
            entidad.Property(p => p.FechaPedido).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(p => p.UsuarioRegistro).WithMany().HasForeignKey(p => p.UsuarioRegistroId);
        });

        modelBuilder.Entity<MovimientoInventario>(entidad =>
        {
            entidad.ToTable("MovimientosInventario");
            entidad.Property(m => m.Cantidad).HasPrecision(12, 2);
            entidad.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
            entidad.Property(m => m.Motivo).HasConversion<string>().HasMaxLength(20);
            entidad.Property(m => m.CostoUnitario).HasPrecision(14, 4);
            entidad.Property(m => m.FechaMovimiento).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(m => m.UsuarioRegistro).WithMany().HasForeignKey(m => m.UsuarioRegistroId);
            entidad.HasOne(m => m.Proveedor).WithMany().HasForeignKey(m => m.ProveedorId);
            entidad.HasOne<PlanProduccion>().WithMany().HasForeignKey(m => m.PlanProduccionId);
            entidad.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId);
        });

        modelBuilder.Entity<ListaPrecio>(entidad =>
        {
            entidad.ToTable("ListasPrecios");
            entidad.Property(l => l.Descuento).HasPrecision(5, 2);
            entidad.Property(l => l.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<PrecioEspecial>(entidad =>
        {
            entidad.ToTable("ListasPreciosReferencias");
            entidad.HasKey(e => new { e.ListaPrecioId, e.ReferenciaId });
            entidad.Property(e => e.Precio).HasPrecision(12, 2);
            entidad.HasOne(e => e.ListaPrecio).WithMany(l => l.Especiales).HasForeignKey(e => e.ListaPrecioId);
            entidad.HasOne(e => e.Referencia).WithMany().HasForeignKey(e => e.ReferenciaId);
        });

        modelBuilder.Entity<Cliente>(entidad =>
        {
            entidad.ToTable("Clientes");
            entidad.Property(c => c.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(c => c.ListaPrecio).WithMany(l => l.Clientes).HasForeignKey(c => c.ListaPrecioId);
        });

        modelBuilder.Entity<Referencia>(entidad =>
        {
            entidad.ToTable("Referencias");
            entidad.Property(r => r.PrecioVenta).HasPrecision(12, 2);
            entidad.Property(r => r.PesoGramos).HasPrecision(12, 2);
            entidad.Property(r => r.Rendimiento).HasPrecision(12, 2);
            entidad.Property(r => r.StockActual).HasPrecision(12, 2).IsConcurrencyToken();
            entidad.Property(r => r.CostoPromedio).HasPrecision(12, 2);
            entidad.Property(r => r.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<RecetaInsumo>(entidad =>
        {
            entidad.ToTable("RecetasInsumos");
            entidad.HasKey(l => new { l.ReferenciaId, l.ProductoId });
            entidad.Property(l => l.Cantidad).HasPrecision(12, 4);
            entidad.HasOne(l => l.Referencia).WithMany(r => r.Receta).HasForeignKey(l => l.ReferenciaId);
            entidad.HasOne(l => l.Producto).WithMany().HasForeignKey(l => l.ProductoId);
        });

        modelBuilder.Entity<PlanProduccion>(entidad =>
        {
            entidad.ToTable("PlanesProduccion");
            entidad.Property(p => p.Capacidad).HasPrecision(12, 2);
            entidad.Property(p => p.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioRegistroId);
        });

        modelBuilder.Entity<PlanProduccionReferencia>(entidad =>
        {
            entidad.ToTable("PlanesProduccionReferencias");
            entidad.HasKey(l => new { l.PlanProduccionId, l.ReferenciaId });
            entidad.Property(l => l.CantidadPlaneada).HasPrecision(12, 2);
            entidad.Property(l => l.CantidadProducida).HasPrecision(12, 2);
            entidad.Property(l => l.CostoUnitario).HasPrecision(14, 4);
            entidad.HasOne(l => l.PlanProduccion).WithMany(p => p.Referencias).HasForeignKey(l => l.PlanProduccionId);
            entidad.HasOne(l => l.Referencia).WithMany().HasForeignKey(l => l.ReferenciaId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(l => l.UsuarioProduccionId);
        });

        modelBuilder.Entity<MovimientoReferencia>(entidad =>
        {
            entidad.ToTable("MovimientosReferencias");
            entidad.Property(m => m.Cantidad).HasPrecision(12, 2);
            entidad.Property(m => m.CostoUnitario).HasPrecision(14, 4);
            entidad.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
            entidad.Property(m => m.Motivo).HasConversion<string>().HasMaxLength(20);
            entidad.Property(m => m.FechaMovimiento).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(m => m.Referencia).WithMany().HasForeignKey(m => m.ReferenciaId);
            entidad.HasOne<PlanProduccion>().WithMany().HasForeignKey(m => m.PlanProduccionId);
            entidad.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId);
            entidad.HasOne<PlanillaRuta>().WithMany().HasForeignKey(m => m.PlanillaRutaId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(m => m.UsuarioRegistroId);
        });

        modelBuilder.Entity<Venta>(entidad =>
        {
            entidad.ToTable("Ventas");
            entidad.Property(v => v.FormaPago).HasConversion<string>().HasMaxLength(15);
            // Si dos personas anulan o devuelven la misma venta a la vez, la segunda no se guarda: la plata no se mueve dos veces.
            entidad.Property(v => v.Total).HasPrecision(14, 2).IsConcurrencyToken();
            entidad.Property(v => v.Anulada).IsConcurrencyToken();
            entidad.Property(v => v.SaldoCambio).HasPrecision(14, 2);
            entidad.Property(v => v.Descuento).HasPrecision(14, 2);
            entidad.Property(v => v.FechaVenta).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne<Venta>().WithMany().HasForeignKey(v => v.CambioDeVentaId);
            entidad.HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId);
            entidad.HasOne(v => v.Vendedor).WithMany().HasForeignKey(v => v.UsuarioVendedorId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(v => v.UsuarioAnulacionId);
            entidad.HasOne(v => v.PlanillaRuta).WithMany().HasForeignKey(v => v.PlanillaRutaId);
        });

        modelBuilder.Entity<VentaReferencia>(entidad =>
        {
            entidad.ToTable("VentasReferencias");
            entidad.HasKey(l => new { l.VentaId, l.ReferenciaId });
            entidad.Property(l => l.Cantidad).HasPrecision(12, 2);
            entidad.Property(l => l.PrecioUnitario).HasPrecision(12, 2);
            entidad.Property(l => l.CostoUnitario).HasPrecision(14, 4);
            entidad.HasOne(l => l.Venta).WithMany(v => v.Lineas).HasForeignKey(l => l.VentaId);
            entidad.HasOne(l => l.Referencia).WithMany().HasForeignKey(l => l.ReferenciaId);
        });

        modelBuilder.Entity<VentaProducto>(entidad =>
        {
            entidad.ToTable("VentasProductos");
            entidad.HasKey(l => new { l.VentaId, l.ProductoId });
            entidad.Property(l => l.Cantidad).HasPrecision(12, 2);
            entidad.Property(l => l.CantidadDevuelta).HasPrecision(12, 2);
            entidad.Property(l => l.PrecioUnitario).HasPrecision(12, 2);
            entidad.Property(l => l.CostoUnitario).HasPrecision(14, 4);
            entidad.Property(l => l.Seccion).HasConversion<string>().HasMaxLength(12);
            entidad.HasOne(l => l.Venta).WithMany(v => v.Insumos).HasForeignKey(l => l.VentaId);
            entidad.HasOne(l => l.Producto).WithMany().HasForeignKey(l => l.ProductoId);
        });

        modelBuilder.Entity<PlanillaRuta>(entidad =>
        {
            entidad.ToTable("PlanillasRuta");
            entidad.HasIndex(p => new { p.UsuarioVendedorId, p.Fecha }).IsUnique();
            entidad.Property(p => p.Total).HasPrecision(14, 2);
            entidad.Property(p => p.ValorDomicilio).HasPrecision(12, 2);
            entidad.Property(p => p.Descuentos).HasPrecision(14, 2);
            entidad.Property(p => p.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(p => p.Vendedor).WithMany().HasForeignKey(p => p.UsuarioVendedorId);
            entidad.HasOne(p => p.ListaPrecio).WithMany().HasForeignKey(p => p.ListaPrecioId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioRegistroId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioCierreId);
        });

        modelBuilder.Entity<PlanillaRutaReferencia>(entidad =>
        {
            entidad.ToTable("PlanillasRutaReferencias");
            entidad.HasKey(l => new { l.PlanillaRutaId, l.ReferenciaId });
            foreach (var cantidad in new[] { nameof(PlanillaRutaReferencia.Ayer), nameof(PlanillaRutaReferencia.Cargue1),
                         nameof(PlanillaRutaReferencia.Cargue2), nameof(PlanillaRutaReferencia.Cargue3),
                         nameof(PlanillaRutaReferencia.Devoluciones), nameof(PlanillaRutaReferencia.Cambios),
                         nameof(PlanillaRutaReferencia.Queda), nameof(PlanillaRutaReferencia.VendidoClientes),
                         nameof(PlanillaRutaReferencia.PrecioUnitario) })
                entidad.Property(cantidad).HasPrecision(12, 2);
            entidad.Property(l => l.CostoUnitario).HasPrecision(14, 4);
            entidad.HasOne(l => l.PlanillaRuta).WithMany(p => p.Lineas).HasForeignKey(l => l.PlanillaRutaId);
            entidad.HasOne(l => l.Referencia).WithMany().HasForeignKey(l => l.ReferenciaId);
        });

        modelBuilder.Entity<Caja>(entidad =>
        {
            entidad.ToTable("Cajas");
            entidad.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(10);
            entidad.Property(c => c.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(c => c.Responsable).WithMany().HasForeignKey(c => c.UsuarioResponsableId);
        });

        modelBuilder.Entity<CategoriaCaja>(entidad =>
        {
            entidad.ToTable("CategoriasCaja");
            entidad.Property(c => c.Area).HasConversion<string>().HasMaxLength(20);
            entidad.Property(c => c.Clasificacion).HasConversion<string>().HasMaxLength(10);
            entidad.Property(c => c.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<MovimientoCaja>(entidad =>
        {
            entidad.ToTable("MovimientosCaja");
            entidad.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
            entidad.Property(m => m.Motivo).HasConversion<string>().HasMaxLength(15);
            entidad.Property(m => m.FormaPago).HasConversion<string>().HasMaxLength(15);
            entidad.Property(m => m.Valor).HasPrecision(14, 2);
            entidad.Property(m => m.FechaRegistro).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(m => m.Caja).WithMany(c => c.Movimientos).HasForeignKey(m => m.CajaId);
            entidad.HasOne(m => m.Categoria).WithMany().HasForeignKey(m => m.CategoriaCajaId);
            entidad.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId);
            entidad.HasOne(m => m.PlanillaRuta).WithMany().HasForeignKey(m => m.PlanillaRutaId);
            entidad.HasOne(m => m.CajaRelacionada).WithMany().HasForeignKey(m => m.CajaRelacionadaId);
            entidad.HasOne(m => m.Cuadre).WithMany().HasForeignKey(m => m.CuadreCajaId);
            entidad.HasOne(m => m.Pedido).WithMany().HasForeignKey(m => m.PedidoId);
            entidad.HasOne(m => m.Vendedor).WithMany().HasForeignKey(m => m.UsuarioVendedorId);
            entidad.HasOne(m => m.Liquidacion).WithMany().HasForeignKey(m => m.LiquidacionComisionId);
            entidad.HasOne<MovimientoCaja>().WithMany().HasForeignKey(m => m.MovimientoAnuladoId);
            entidad.HasOne(m => m.Registro).WithMany().HasForeignKey(m => m.UsuarioRegistroId);
        });

        modelBuilder.Entity<ComisionVendedor>(entidad =>
        {
            entidad.ToTable("ComisionesVendedores");
            entidad.HasKey(c => c.UsuarioVendedorId);
            entidad.Property(c => c.TipoFijo).HasConversion<string>().HasMaxLength(10);
            entidad.Property(c => c.BasePorcentaje).HasConversion<string>().HasMaxLength(10);
            entidad.Property(c => c.ValorFijo).HasPrecision(14, 2);
            entidad.Property(c => c.Porcentaje).HasPrecision(5, 2);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioVendedorId);
            entidad.HasMany(c => c.Tramos).WithOne().HasForeignKey(t => t.UsuarioVendedorId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ComisionTramo>(entidad =>
        {
            entidad.ToTable("ComisionesTramos");
            entidad.HasKey(t => new { t.UsuarioVendedorId, t.Desde });
            entidad.Property(t => t.Desde).HasPrecision(14, 2);
            entidad.Property(t => t.Porcentaje).HasPrecision(5, 2);
        });

        modelBuilder.Entity<LiquidacionComision>(entidad =>
        {
            entidad.ToTable("LiquidacionesComision");
            entidad.HasIndex(l => new { l.UsuarioVendedorId, l.Desde }).IsUnique();
            foreach (var valor in new[] { nameof(LiquidacionComision.Venta), nameof(LiquidacionComision.Fijo),
                         nameof(LiquidacionComision.ValorPorcentaje), nameof(LiquidacionComision.Vales), nameof(LiquidacionComision.Total) })
                entidad.Property(valor).HasPrecision(14, 2);
            entidad.Property(l => l.Porcentaje).HasPrecision(5, 2);
            entidad.Property(l => l.FechaRegistro).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(l => l.Vendedor).WithMany().HasForeignKey(l => l.UsuarioVendedorId);
            entidad.HasOne<Caja>().WithMany().HasForeignKey(l => l.CajaId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(l => l.UsuarioRegistroId);
        });

        modelBuilder.Entity<CuadreCaja>(entidad =>
        {
            entidad.ToTable("CuadresCaja");
            entidad.Property(c => c.SaldoSistema).HasPrecision(14, 2);
            entidad.Property(c => c.SaldoContado).HasPrecision(14, 2);
            entidad.Property(c => c.FechaCuadre).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(c => c.Caja).WithMany().HasForeignKey(c => c.CajaId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioRegistroId);
        });

        modelBuilder.Entity<CierreCaja>(entidad =>
        {
            entidad.ToTable("CierresCaja");
            entidad.Property(c => c.Base).HasPrecision(14, 2);
            entidad.Property(c => c.Efectivo).HasPrecision(14, 2);
            entidad.Property(c => c.Transferencias).HasPrecision(14, 2);
            entidad.Property(c => c.Tarjetas).HasPrecision(14, 2);
            entidad.HasOne(c => c.Registro).WithMany().HasForeignKey(c => c.UsuarioRegistroId);
            entidad.HasOne(c => c.Encargado).WithMany().HasForeignKey(c => c.UsuarioCajaId);
        });

        modelBuilder.Entity<BaseCaja>(entidad =>
        {
            entidad.ToTable("BasesCaja");
            entidad.Property(b => b.Valor).HasPrecision(14, 2);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(b => b.UsuarioRegistroId);
            entidad.HasOne<Usuario>().WithMany().HasForeignKey(b => b.UsuarioCajaId);
        });

        modelBuilder.Entity<UsuarioPasskey>(entidad =>
        {
            entidad.ToTable("UsuarioPasskeys");
            entidad.Property(p => p.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(p => p.Usuario).WithMany(u => u.Passkeys).HasForeignKey(p => p.UsuarioId);
        });

        modelBuilder.Entity<AuditoriaAcceso>(entidad =>
        {
            entidad.ToTable("AuditoriaAccesos");
            entidad.Property(a => a.Fecha).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<SolicitudReinicioAuth>(entidad =>
        {
            entidad.ToTable("SolicitudesReinicioAuth");
            entidad.Property(s => s.FechaSolicitud).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(s => s.Usuario).WithMany().HasForeignKey(s => s.UsuarioId);
            entidad.HasOne(s => s.ResueltaPor).WithMany().HasForeignKey(s => s.ResueltaPorId);
        });

        modelBuilder.Entity<Notificacion>(entidad =>
        {
            entidad.ToTable("Notificaciones");
            entidad.Property(n => n.Fecha).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<ConfiguracionSistema>(entidad =>
        {
            entidad.ToTable("ConfiguracionSistema");
            entidad.HasKey(c => c.Clave);
        });

        modelBuilder.Entity<ProductoImagen>(entidad =>
        {
            entidad.ToTable("ProductoImagenes");
            entidad.HasKey(i => i.ProductoId);
            entidad.HasOne(i => i.Producto).WithOne().HasForeignKey<ProductoImagen>(i => i.ProductoId);
        });

        modelBuilder.Entity<TemporadaLogin>(entidad =>
        {
            entidad.ToTable("TemporadasLogin");
            entidad.Property(t => t.FechaActualizacion).HasDefaultValueSql("SYSDATETIME()");
        });

        modelBuilder.Entity<RegistroAsistencia>(entidad =>
        {
            entidad.ToTable("RegistrosAsistencia");
            entidad.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId);
            entidad.HasOne<PuntoMarcacion>().WithMany().HasForeignKey(a => a.PuntoMarcacionId);
        });

        modelBuilder.Entity<FotoAsistencia>(entidad =>
        {
            entidad.ToTable("FotosAsistencia");
            entidad.HasKey(f => f.RegistroAsistenciaId);
            entidad.HasOne<RegistroAsistencia>().WithOne(a => a.Foto).HasForeignKey<FotoAsistencia>(f => f.RegistroAsistenciaId);
        });

        modelBuilder.Entity<PuntoMarcacion>(entidad =>
        {
            entidad.ToTable("PuntosMarcacion");
            entidad.Property(p => p.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
            entidad.HasOne(p => p.CreadoPor).WithMany().HasForeignKey(p => p.CreadoPorId);
        });

        foreach (var relacion in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            relacion.DeleteBehavior = DeleteBehavior.Restrict;
        }

        FiltrarPorEmpresa(modelBuilder);
    }

    /// <summary>
    /// Tablas sin EmpresaId: comunes a todas las empresas, o del usuario (se consultan siempre por su UsuarioId).
    /// </summary>
    private static readonly HashSet<Type> Globales =
        [typeof(Empresa), typeof(EmpresaModulo), typeof(CedulaIngreso), typeof(Rol), typeof(UnidadMedida), typeof(ConfiguracionSistema), typeof(TemporadaLogin),
         typeof(UsuarioPasskey), typeof(Notificacion)];

    /// <summary>
    /// fila.EmpresaId == EmpresaActual en todas las tablas de empresa. En Usuarios también entran los globales
    /// (el Desarrollador), que trabajan en cualquier empresa.
    /// </summary>
    private void FiltrarPorEmpresa(ModelBuilder modelBuilder)
    {
        var actual = Expression.Property(Expression.Constant(this), nameof(EmpresaActual));
        foreach (var tipo in modelBuilder.Model.GetEntityTypes().Select(t => t.ClrType))
        {
            if (!typeof(IDeEmpresa).IsAssignableFrom(tipo) && !typeof(IEmpresaOpcional).IsAssignableFrom(tipo))
            {
                // Una tabla nueva sin empresa mostraría sus datos a todas: la app no arranca hasta que se decida.
                if (!Globales.Contains(tipo))
                    throw new InvalidOperationException($"{tipo.Name} debe implementar IDeEmpresa (ver multi_empresa.sql) o ir en Globales.");
                continue;
            }

            var fila = Expression.Parameter(tipo, "fila");
            var empresa = Expression.Convert(Expression.Property(fila, nameof(IDeEmpresa.EmpresaId)), typeof(int?));
            Expression filtro = Expression.Equal(empresa, actual);
            if (tipo == typeof(Usuario)) filtro = Expression.OrElse(filtro, Expression.Equal(empresa, Expression.Constant(null, typeof(int?))));
            modelBuilder.Entity(tipo).HasQueryFilter(Expression.Lambda(filtro, fila));
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        MarcarEmpresa();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        MarcarEmpresa();
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException error) when (error.Entries.Any(e => e.Entity is Producto or Referencia))
        {
            throw new ExistenciasCambiaronException();
        }
    }

    /// <summary>Lo nuevo queda en la empresa de la sesión (nunca en la que diga un formulario); lo de otra empresa no se toca.</summary>
    private void MarcarEmpresa()
    {
        ChangeTracker.DetectChanges();
        var actual = EmpresaActual;
        foreach (var entrada in ChangeTracker.Entries())
        {
            switch (entrada.Entity, entrada.State)
            {
                case (IDeEmpresa fila, EntityState.Added):
                    fila.EmpresaId = actual ?? throw new ReglaNegocioException("Primero entra a una empresa desde «Empresas».");
                    break;
                case (IEmpresaOpcional fila, EntityState.Added):
                    fila.EmpresaId = actual;
                    break;
                case (IDeEmpresa fila, EntityState.Modified or EntityState.Deleted):
                    ComprobarEmpresa(entrada, fila.EmpresaId, actual);
                    break;
                case (IEmpresaOpcional { EmpresaId: not null } fila, EntityState.Modified or EntityState.Deleted):
                    ComprobarEmpresa(entrada, fila.EmpresaId, actual);
                    break;
            }
        }
    }

    private static void ComprobarEmpresa(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entrada, int? empresaFila, int? actual)
    {
        if (empresaFila != actual || entrada.Property(nameof(IDeEmpresa.EmpresaId)).IsModified)
            throw new InvalidOperationException($"Se intentó cambiar una fila de {entrada.Metadata.ClrType.Name} de otra empresa.");
    }
}
