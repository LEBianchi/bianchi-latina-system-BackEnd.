using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. ZONA DE INYECCIÓN DE DEPENDENCIAS
// ==========================================

// A. Base de Datos
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=bianchi_latina.db"));

// B. Servicios de Negocio
builder.Services.AddScoped<ProductoService>();
builder.Services.AddScoped<VentaService>();

// C. Controladores
builder.Services.AddControllers();

// D. Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// E. CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ==========================================
// 2. PIPELINE HTTP (CONFIGURACIÓN VISUAL)
// ==========================================

// --- ESTO ES LO NUEVO QUE HACE QUE SE VEA LA PÁGINA ---
app.UseDefaultFiles(); // 1. Busca automáticamente index.html en wwwroot
app.UseStaticFiles();  // 2. Permite servir los archivos CSS, JS e imágenes
// ------------------------------------------------------

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("PermitirTodo");

app.UseAuthorization();

app.MapControllers();

// --- ESTO ES VITAL PARA REACT ---
// Si la ruta no coincide con la API, devuelve index.html (para que React maneje la ruta)
app.MapFallbackToFile("index.html");
// --------------------------------

// ==========================================
// 3. MIGRACIÓN AUTOMÁTICA AL INICIAR
// ==========================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        context.Database.Migrate();
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error al migrar la DB.");
    }
}

app.Run();