using Api.Ordenes.Data;
using Api.Ordenes.Services;
using FastEndpoints;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFastEndpoints();
builder.Services.AddDbContext<OrdenesDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("bdordenes")
        ?? throw new InvalidOperationException("La cadena de conexión 'bdordenes' no está configurada.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddSingleton<ServiceBusClient>(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("servicebus")
        ?? throw new InvalidOperationException("La cadena de conexión 'servicebus' no está configurada.");

    return new ServiceBusClient(connectionString);
});

builder.Services.AddHostedService<ActualizarEstadoProductoProcesadoService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdenesDbContext>();
    db.Database.EnsureCreated();

    db.Database.ExecuteSqlRaw(@"ALTER TABLE ""ProductosOrdenes""
        ADD COLUMN IF NOT EXISTS ""FechaModificacion"" timestamp with time zone NOT NULL DEFAULT now();");
}

app.UseHttpsRedirection();
app.UseFastEndpoints();

app.Run();
