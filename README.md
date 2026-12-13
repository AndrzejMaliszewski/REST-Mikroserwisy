# System rozproszony z użyciem REST API

Dwa niezależne mikroserwisy w C# i ASP.NET Core Minimal API. Serwis Magazynowy sprawdza istnienie produktu przez HTTP w Serwisie Produktów, a następnie zwraca jego stan magazynowy. Dane znajdują się w pamięci obu aplikacji.

## Uruchomienie

Otwórz folder repozytorium w VS Code. Uruchom polecenia w dwóch osobnych terminalach z katalogu głównego projektu.

Terminal 1:

-powershell
dotnet run --project ProductService


Terminal 2:

-powershell
dotnet run --project StockService


Serwis Produktów nasłuchuje na -http://localhost:8001, a Serwis Magazynowy na -http://localhost:8002. Zatrzymanie każdego serwera: Ctrl+C w jego terminalu.

## Architektura

Klient -- GET /stock/{productId} --> StockService :8002
                                          |
                                          | GET /products/{id}
                                          v
                                   ProductService :8001

Każdy serwis to osobny proces, osobny projekt i własny słownik danych. Nie istnieje bezpośrednia zależność między projektami. Serwis Magazynowy korzysta z IHttpClientFactory. Adres Serwisu Produktów można zmienić w StockService/appsettings.json (ProductServiceUrl, z ukośnikiem na końcu). Wspólny identyfikator żądania w logach (`X-Request-ID`) ułatwia śledzenie wywołań między serwisami.

## Kontrakt API

| Metoda i ścieżka | Port | Sukces | Nieistniejący produkt |
|---|---:|---|---|
| GET /products/{id} | 8001 | 200, id, name, price | 404, message |
| GET /stock/{productId} | 8002 | 200, productId, quantity | 404, message |

Magazyn dodatkowo zwraca 503 przy błędzie połączenia, 504 po przekroczeniu limitu czasu (5 sekund) i 502 przy nieoczekiwanym statusie z Serwisu Produktów. Istniejący produkt bez zapasu ma ilość 0, nie 404.
