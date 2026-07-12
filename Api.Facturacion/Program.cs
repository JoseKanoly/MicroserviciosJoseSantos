using Api.Facturacion.Data;
using Api.Facturacion.Services;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FacturacionDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("bdfacturaciones")
        ?? throw new InvalidOperationException("La cadena de conexión 'bdfacturaciones' no está configurada.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddSingleton<ServiceBusClient>(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("servicebus")
        ?? throw new InvalidOperationException("La cadena de conexión 'servicebus' no está configurada.");

    return new ServiceBusClient(connectionString);
});

builder.Services.AddHostedService<ProcesarProductosOrdenesService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FacturacionDbContext>();
    db.Database.EnsureCreated();
}

app.Run();
