var builder = DistributedApplication.CreateBuilder(args);

var serviceBus = builder
    .AddAzureServiceBus("servicebus")
    .RunAsEmulator();

serviceBus.AddServiceBusQueue("productos-ordenes", "productos-ordenes");
serviceBus.AddServiceBusQueue("productos-procesados", "productos-procesados");

builder.AddAsbEmulatorUi("asb-ui", serviceBus);

var postgres = builder
    .AddPostgres("postgres")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin(o => o.WithHostPort(5555));

var bdOrdenes = postgres.AddDatabase("bdordenes");
var bdFacturaciones = postgres.AddDatabase("bdfacturaciones");

builder
    .AddProject<Projects.Api_Facturacion>("api-facturacion")
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithReference(bdFacturaciones)
    .WaitFor(bdFacturaciones);

builder
    .AddProject<Projects.Api_Ordenes>("api-ordenes")
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithReference(bdOrdenes)
    .WaitFor(bdOrdenes);

builder.Build().Run();
