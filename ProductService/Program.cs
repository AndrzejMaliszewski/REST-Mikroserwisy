var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Katalog produktów przechowywany niezależnie od magazynu.
var products = new Dictionary<int, Product>
{
    [123] = new(123, "Laptop", 4500.00m),
    [124] = new(124, "Monitor", 1200.00m),
    [125] = new(125, "Klawiatura", 250.00m)
};

app.MapGet("/products/{id:int}", (int id, HttpContext context) =>
{
    var requestId = context.Request.Headers["X-Request-ID"].ToString();
    if (string.IsNullOrWhiteSpace(requestId))
        requestId = Guid.NewGuid().ToString("N")[..8];

    app.Logger.LogInformation("[{RequestId}] GET /products/{Id}", requestId, id);

    if (!products.TryGetValue(id, out var product))
    {
        app.Logger.LogInformation("[{RequestId}] 404 - produkt {Id} nie istnieje", requestId, id);
        return Results.NotFound(new { message = $"Produkt o ID {id} nie istnieje." });
    }

    app.Logger.LogInformation("[{RequestId}] 200 - znaleziono produkt {Id}", requestId, id);
    return Results.Ok(product);
});

app.Run("http://localhost:8001");

record Product(int Id, string Name, decimal Price);
