using Api.Ordenes.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFastEndpoints();
builder.Services.AddDbContext<OrdenesDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("bdordenes")
        ?? throw new InvalidOperationException("La cadena de conexión 'bdordenes' no está configurada.");

    options.UseNpgsql(connectionString);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdenesDbContext>();
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
}

app.UseHttpsRedirection();
app.UseFastEndpoints();

app.Run();
