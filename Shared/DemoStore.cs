using System.Collections.Concurrent;

namespace Shared;

public sealed class DemoStore
{
    private int _nextItemId = 2;
    private int _nextProductId = 2;
    private int _nextOrderId = 1;

    public ConcurrentDictionary<int, Item> Items { get; } = new(
        new[]
        {
            new KeyValuePair<int, Item>(1, new Item(1, "Keyboard", "Compact mechanical keyboard")),
            new KeyValuePair<int, Item>(2, new Item(2, "Mouse", "Wireless mouse"))
        });

    public ConcurrentDictionary<int, Product> Products { get; } = new(
        new[]
        {
            new KeyValuePair<int, Product>(1, new Product(1, "Laptop", 1299.00m, 12)),
            new KeyValuePair<int, Product>(2, new Product(2, "Monitor", 349.00m, 25))
        });

    public ConcurrentDictionary<int, Order> Orders { get; } = new(
        new[]
        {
            new KeyValuePair<int, Order>(1, new Order(
                1,
                "Alex Johnson",
                new[] { new OrderLine(1, 1), new OrderLine(2, 2) },
                "Pending",
                DateTimeOffset.UtcNow))
        });

    public int NextItemId() => Interlocked.Increment(ref _nextItemId);

    public int NextProductId() => Interlocked.Increment(ref _nextProductId);

    public int NextOrderId() => Interlocked.Increment(ref _nextOrderId);
}
