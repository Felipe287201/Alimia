using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Alimia.Api.Controllers.Ayudantes;
using Alimia.Api.Controllers;
using Alimia.Api.Data;
using Alimia.Api.Excepciones;
using Alimia.Api.Seguridad;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.WebEncoders;

var esComando = ComandosConsola.EsComando(args);
var builder = WebApplication.CreateBuilder(esComando ? Array.Empty<string>() : args);

// SQL Server 2016, la versión del hosting: EF no usa funciones más nuevas.
const int NivelCompatibilidadSql = 130;
var cadenaConexion = builder.Configuration.GetConnectionString("Alimia");

// Cada petición trabaja con una empresa: la base la filtra (AlimiaDbContext) y SQL Server la vigila (EmpresaEnConexion).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ContextoEmpresa>();
builder.Services.AddScoped<EmpresaEnConexion>();
builder.Services.AddDbContext<AlimiaDbContext>((servicios, opciones) => opciones
    .UseSqlServer(cadenaConexion, sql => sql.UseCompatibilityLevel(NivelCompatibilidadSql))
    .AddInterceptors(servicios.GetRequiredService<EmpresaEnConexion>())
    // Las relaciones obligatorias apuntan siempre a filas de la misma empresa: el filtro no deja huecos.
    .ConfigureWarnings(avisos => avisos.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

builder.Services.AddScoped<IEmpresaServicio, EmpresaServicio>();

builder.Services.AddScoped<IInicioServicio, InicioServicio>();
builder.Services.AddScoped<IProductoServicio, ProductoServicio>();
builder.Services.AddScoped<IPedidoServicio, PedidoServicio>();
builder.Services.AddScoped<IProveedorServicio, ProveedorServicio>();
builder.Services.AddScoped<IReferenciaServicio, ReferenciaServicio>();
builder.Services.AddScoped<IProduccionServicio, ProduccionServicio>();
builder.Services.AddScoped<IClienteServicio, ClienteServicio>();
builder.Services.AddScoped<IVentaServicio, VentaServicio>();
builder.Services.AddScoped<IPlanillaRutaServicio, PlanillaRutaServicio>();
builder.Services.AddScoped<ICajaVentas, CajaVentas>();
builder.Services.AddScoped<AccesoCajas>();
builder.Services.AddScoped<ICajaServicio, CajaServicio>();
builder.Services.AddScoped<ICuentaServicio, CuentaServicio>();
builder.Services.AddScoped<IComisionServicio, ComisionServicio>();
builder.Services.AddScoped<IResultadoServicio, ResultadoServicio>();
builder.Services.AddScoped<IConsumoServicio, ConsumoServicio>();
builder.Services.AddScoped<IRegistroServicio, RegistroServicio>();
builder.Services.AddScoped<IAsistenciaServicio, AsistenciaServicio>();
builder.Services.AddScoped<IPuntoVentaServicio, PuntoVentaServicio>();
builder.Services.AddScoped<IInventarioPrendasServicio, InventarioPrendasServicio>();
builder.Services.AddScoped<ICierreCajaServicio, CierreCajaServicio>();

// Seguridad del inicio de sesión
var proteccionDatos = builder.Services.AddDataProtection().SetApplicationName("Alimia");
// Fuera del PC de desarrollo las llaves van en la base (en el hosting no sobreviven a un reinicio de IIS).
if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddDbContext<ContextoLlavesProteccion>(opciones =>
        opciones.UseSqlServer(cadenaConexion, sql => sql.UseCompatibilityLevel(NivelCompatibilidadSql)));
    proteccionDatos.PersistKeysToDbContext<ContextoLlavesProteccion>();
}
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient(ClavesFiltradas.NombreCliente, cliente =>
{
    cliente.BaseAddress = new Uri("https://api.pwnedpasswords.com/");
    cliente.Timeout = TimeSpan.FromSeconds(4);
    cliente.DefaultRequestHeaders.Add("Add-Padding", "true");
    cliente.DefaultRequestHeaders.UserAgent.ParseAdd("Alimia");
});
builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection("Correo"));
builder.Services.AddSingleton<ColaCorreos>();
builder.Services.AddHostedService<EnviadorCorreos>();
builder.Services.AddSingleton<ProteccionIntentos>();
builder.Services.AddSingleton<IngresosPendientes>();
builder.Services.AddSingleton<SecretosTotp>();
builder.Services.AddSingleton<ClavesFiltradas>();
builder.Services.AddScoped<PoliticaClaves>();
builder.Services.AddScoped<ConfiguracionSeguridad>();
builder.Services.AddScoped<Auditoria>();
builder.Services.AddScoped<AccesosModulos>();
builder.Services.AddScoped<IAuthorizationHandler, MembresiaAlDiaManejador>();
builder.Services.AddScoped<IAuthorizationHandler, AccesoModuloManejador>();
builder.Services.AddScoped<IAuthorizationHandler, InventarioPuntoVentaManejador>();
builder.Services.AddScoped<IAuthorizationHandler, EliminarVentasManejador>();
builder.Services.AddScoped<IAuthorizationHandler, VistaPuntoVentaManejador>();
builder.Services.AddScoped<Notificador>();
builder.Services.AddScoped<IAutenticacionServicio, AutenticacionServicio>();
builder.Services.AddScoped<IMiSeguridadServicio, MiSeguridadServicio>();
builder.Services.AddScoped<IAdministracionServicio, AdministracionServicio>();
builder.Services.AddScoped<ISedeServicio, SedeServicio>();
builder.Services.AddScoped<ICargoServicio, CargoServicio>();
builder.Services.AddScoped<ITemporadaServicio, TemporadaServicio>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(Sesiones.ConfigurarCookie);
builder.Services.AddAuthorization(Politicas.Configurar);
builder.Services.AddHsts(opciones => opciones.MaxAge = TimeSpan.FromDays(365));

builder.Services.AddScoped<DatosSesionFiltro>();
// Las vistas escriben tildes y eñes tal cual (Razor por defecto las convierte en entidades &#xF3;).
builder.Services.Configure<WebEncoderOptions>(opciones => opciones.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddControllersWithViews(opciones =>
    {
        opciones.ValueProviderFactories.RemoveType<FormValueProviderFactory>();
        opciones.ValueProviderFactories.RemoveType<JQueryFormValueProviderFactory>();
        opciones.ValueProviderFactories.Add(new FormularioInvarianteFactory());
        MensajesValidacion.Configurar(opciones);
    })
    .AddJsonOptions(opciones =>
        opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<ManejadorExcepcionesGlobal>();
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (esComando) return await ComandosConsola.EjecutarAsync(app.Services, args);

await TablasCajaTemporal.CrearAsync(cadenaConexion, app.Logger);

// Las excepciones de la API y de las vistas parciales salen como JSON (ManejadorExcepcionesGlobal); las de las páginas,
// y las páginas que no existen, en la página de error.
app.UseExceptionHandler(Paginas.Error);
app.UseWhen(contexto => !Paginas.EsDeDatos(contexto.Request),
    pagina => pagina.UseStatusCodePagesWithReExecute($"{Paginas.Error}/{{0}}"));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCabecerasSeguridad();

app.UseStaticFiles(Intermedios.ArchivosEstaticos);
// Explícito y después de las páginas de error: así la re-ejecución en /error/{código} vuelve a buscar su ruta.
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
return 0;
