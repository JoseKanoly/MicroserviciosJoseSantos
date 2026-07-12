using System.Text.Json;
using Api.Facturacion.Data;
using Api.Facturacion.Models;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

namespace Api.Facturacion.Services;

public sealed class ProcesarProductosOrdenesService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ServiceBusClient _serviceBusClient;
    private ServiceBusProcessor? _processor;

    public ProcesarProductosOrdenesService(IServiceScopeFactory scopeFactory, ServiceBusClient serviceBusClient)
    {
        _scopeFactory = scopeFactory;
        _serviceBusClient = serviceBusClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = _serviceBusClient.CreateProcessor("productos-ordenes", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 1
        });

        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        var payload = JsonSerializer.Deserialize<ProductoOrdenCreadoMessage>(args.Message.Body.ToString(), JsonOptions);

        if (payload is null)
        {
            await args.DeadLetterMessageAsync(args.Message, "InvalidMessage", "No se pudo deserializar el mensaje.", args.CancellationToken);
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FacturacionDbContext>();

        var facturado = new ProductoFacturado
        {
            ProductoId = payload.Id,
            NombreProducto = payload.NombreProducto,
            Cantidad = payload.Cantidad,
            FechaProcesado = DateTime.UtcNow
        };

        db.ProductosFacturados.Add(facturado);
        await db.SaveChangesAsync(args.CancellationToken);

        await using var sender = _serviceBusClient.CreateSender("productos-procesados");
        var processedMessage = new ServiceBusMessage(BinaryData.FromObjectAsJson(new
        {
            productoId = payload.Id
        }))
        {
            ContentType = "application/json",
            Subject = "ProductoProcesado"
        };

        await sender.SendMessageAsync(processedMessage, args.CancellationToken);
        await args.CompleteMessageAsync(args.Message, args.CancellationToken);
    }

    private static Task HandleErrorAsync(ProcessErrorEventArgs args) => Task.CompletedTask;

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }

    private sealed class ProductoOrdenCreadoMessage
    {
        public int Id { get; set; }

        public string NombreProducto { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        public string Estado { get; set; } = string.Empty;

        public DateTime FechaCreacion { get; set; }
    }
}