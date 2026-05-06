using BianchiLatina.Backend.Data;
using BianchiLatina.Backend.Services;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;


QuestPDF.Settings.License = LicenseType.Community;
var builder = WebApplication.CreateBuilder(args);

// 1. Base de Datos
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=bianchi_latina.db"));

// 2. CORS (Habilitado TOTALMENTE por defecto)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

builder.Services.AddScoped<VentaService>();
builder.Services.AddScoped<ProductoService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Escuchar en todos lados
builder.WebHost.UseUrls("http://0.0.0.0:5000");

var app = builder.Build();

// Crear DB
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

// 3. Usar CORS (Sin nombre, usa la default)
app.UseCors();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();