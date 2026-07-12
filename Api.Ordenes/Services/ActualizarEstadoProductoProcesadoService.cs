using System.Text.Json;
using Api.Ordenes.Data;
using Microsoft.EntityFrameworkCore;
using Azure.Messaging.ServiceBus;

namespace Api.Ordenes.Services;

public sealed class ActualizarEstadoProductoProcesadoService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ServiceBusClient _serviceBusClient;
    private ServiceBusProcessor? _processor;

    public ActualizarEstadoProductoProcesadoService(IServiceScopeFactory scopeFactory, ServiceBusClient serviceBusClient)
    {
        _scopeFactory = scopeFactory;
        _serviceBusClient = serviceBusClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = _serviceBusClient.CreateProcessor("productos-procesados", new ServiceBusProcessorOptions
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
        var payload = JsonSerializer.Deserialize<ProductoProcesadoMessage>(args.Message.Body.ToString(), JsonOptions);

        if (payload is null || payload.ProductoId <= 0)
        {
            await args.DeadLetterMessageAsync(args.Message, "InvalidMessage", "No se pudo deserializar el mensaje de producto procesado.", args.CancellationToken);
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdenesDbContext>();

        var producto = await db.ProductosOrdenes.SingleOrDefaultAsync(x => x.Id == payload.ProductoId, args.CancellationToken);

        if (producto is null)
        {
            await args.DeadLetterMessageAsync(args.Message, "ProductoNoEncontrado", $"No existe el producto {payload.ProductoId}.", args.CancellationToken);
            return;
        }

        producto.Estado = "Procesado";
        producto.FechaModificacion = DateTime.UtcNow;
        await db.SaveChangesAsync(args.CancellationToken);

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

    private sealed class ProductoProcesadoMessage
    {
        public int ProductoId { get; set; }
    }
}