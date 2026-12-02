namespace Contracts.V1;

public sealed record Item(int Id, string Name, string Description);

public sealed record ItemRequest(string Name, string Description);

public sealed record Product(int Id, string Name, decimal Price, int Stock);

public sealed record ProductRequest(string Name, decimal Price, int Stock);

public sealed record StockRequest(int Quantity);

public sealed record OrderLine(int ProductId, int Quantity);

public sealed record Order(int Id, string CustomerName, IReadOnlyList<OrderLine> Items, string Status, DateTimeOffset CreatedAt);

public sealed record OrderRequest(string CustomerName, IReadOnlyList<OrderLine> Items, string Status);
