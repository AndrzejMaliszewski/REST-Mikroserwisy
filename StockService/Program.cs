using System.Net;

var builder = WebApplication.CreateBuilder(args);

// Klient HTTP zarejestrowany w kontenerze DI.
builder.Services.AddHttpClient("Products", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ProductServiceUrl"] ?? "http://localhost:8001/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

// Niezależny magazyn: brak wpisu oznacza zerowy stan istniejącego produktu.
var stock = new Dictionary<int, int>
{
    [123] = 15,
    [124] = 8,
    [125] = 0
};

app.MapGet("/stock/{productId:int}", async (
    int productId, IHttpClientFactory clientFactory, CancellationToken cancellationToken) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    app.Logger.LogInformation("[{RequestId}] GET /stock/{Id}", requestId, productId);

    var client = clientFactory.CreateClient("Products");
    using var request = new HttpRequestMessage(HttpMethod.Get, $"products/{productId}");
    request.Headers.Add("X-Request-ID", requestId);

    try
    {
        app.Logger.LogInformation("[{RequestId}] -> GET {Url}", requestId,
            new Uri(client.BaseAddress!, request.RequestUri!));
        using var response = await client.SendAsync(request, cancellationToken);
        app.Logger.LogInformation("[{RequestId}] <- Serwis Produktow: HTTP {Status}",
            requestId, (int)response.StatusCode);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            app.Logger.LogInformation("[{RequestId}] 404 - produkt nie istnieje", requestId);
            return Results.NotFound(new { message = $"Produkt o ID {productId} nie istnieje." });
        }

        if (response.StatusCode != HttpStatusCode.OK)
        {
            app.Logger.LogWarning("[{RequestId}] 502 - nieoczekiwana odpowiedz serwisu produktow", requestId);
            return Results.Json(new { message = "Nieprawidłowa odpowiedź Serwisu Produktów." }, statusCode: 502);
        }

        var quantity = stock.GetValueOrDefault(productId, 0);
        app.Logger.LogInformation("[{RequestId}] 200 - stan magazynowy: {Quantity}", requestId, quantity);
        return Results.Ok(new { productId, quantity });
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        app.Logger.LogWarning("[{RequestId}] 504 - przekroczono limit czasu", requestId);
        return Results.Json(new { message = "Serwis Produktów nie odpowiedział na czas." }, statusCode: 504);
    }
    catch (HttpRequestException ex)
    {
        app.Logger.LogWarning("[{RequestId}] 503 - brak polaczenia: {Error}", requestId, ex.Message);
        return Results.Json(new { message = "Serwis Produktów jest niedostępny." }, statusCode: 503);
    }
});

app.Run("http://localhost:8002");
