namespace Shared.Endpoints;

public static class OrderEndpoints
{
    public static RouteGroupBuilder MapOrderReadEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup($"{ApiRoutes.V1}/orders").WithTags("Orders");
        MapReadRoutes(group);
        return group;
    }

    public static RouteGroupBuilder MapOrderManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup($"{ApiRoutes.V1}/orders").WithTags("Orders");
        MapReadRoutes(group);

        group.MapPost("/", (OrderRequest request, DemoStore store) =>
        {
            if (!IsValid(request))
            {
                return Results.BadRequest(new { message = "Customer name and at least one valid order line are required." });
            }

            var id = store.NextOrderId();
            var order = new Order(id, request.CustomerName, request.Items.ToArray(), request.Status, DateTimeOffset.UtcNow);
            store.Orders[id] = order;
            return Results.Created($"{ApiRoutes.V1}/orders/{id}", order);
        });

        group.MapPut("/{id:int}", (int id, OrderRequest request, DemoStore store) =>
        {
            if (!IsValid(request))
            {
                return Results.BadRequest(new { message = "Customer name and at least one valid order line are required." });
            }

            if (!store.Orders.TryGetValue(id, out var existing))
            {
                return Results.NotFound();
            }

            var order = existing with
            {
                CustomerName = request.CustomerName,
                Items = request.Items.ToArray(),
                Status = request.Status
            };
            store.Orders[id] = order;
            return Results.Ok(order);
        });

        group.MapDelete("/{id:int}", (int id, DemoStore store) =>
            store.Orders.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

        return group;
    }

    private static void MapReadRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/", (DemoStore store) =>
            Results.Ok(store.Orders.Values.OrderBy(order => order.Id)));

        group.MapGet("/{id:int}", (int id, DemoStore store) =>
            store.Orders.TryGetValue(id, out var order) ? Results.Ok(order) : Results.NotFound());
    }

    private static bool IsValid(OrderRequest request) =>
        !string.IsNullOrWhiteSpace(request.CustomerName)
        && !string.IsNullOrWhiteSpace(request.Status)
        && request.Items is { Count: > 0 }
        && request.Items.All(item => item.ProductId > 0 && item.Quantity > 0);
}
