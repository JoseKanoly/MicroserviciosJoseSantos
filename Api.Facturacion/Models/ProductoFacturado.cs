namespace Api.Facturacion.Models;

public class ProductoFacturado
{
    public int Id { get; set; }

    public int ProductoId { get; set; }

    public string NombreProducto { get; set; } = string.Empty;

    public int Cantidad { get; set; }

    public DateTime FechaProcesado { get; set; } = DateTime.UtcNow;
}