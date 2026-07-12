using Api.Ordenes.Data;
using Api.Ordenes.Models;
using FastEndpoints;

namespace Api.Ordenes.Endpoints;

public sealed class CrearProductoEndpoint : Endpoint<CrearProductoRequest, ProductoOrdenResponse>
{
    private readonly OrdenesDbContext _db;

    public CrearProductoEndpoint(OrdenesDbContext db)
    {
        _db = db;
    }

    public override void Configure()
    {
        Post("/api/ordenes/productos");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CrearProductoRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.NombreProducto) || req.Cantidad <= 0)
        {
            await HttpContext.Response.SendAsync(new
            {
                mensaje = "NombreProducto y Cantidad son obligatorios."
            }, StatusCodes.Status400BadRequest, null, ct);

            return;
        }

        var producto = new ProductoOrden
        {
            NombreProducto = req.NombreProducto.Trim(),
            Cantidad = req.Cantidad,
            Estado = "Pendiente",
            FechaCreacion = DateTime.UtcNow
        };

        _db.ProductosOrdenes.Add(producto);
        await _db.SaveChangesAsync(ct);

        var response = new ProductoOrdenResponse(
            producto.Id,
            producto.NombreProducto,
            producto.Cantidad,
            producto.Estado,
            producto.FechaCreacion);

        await HttpContext.Response.SendAsync(response, StatusCodes.Status201Created, null, ct);
    }
}

public sealed class CrearProductoRequest
{
    public string? NombreProducto { get; set; }

    public int Cantidad { get; set; }
}

public sealed record ProductoOrdenResponse(int Id, string NombreProducto, int Cantidad, string Estado, DateTime FechaCreacion);