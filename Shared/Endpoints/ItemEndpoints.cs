namespace Shared.Endpoints;

public static class ItemEndpoints
{
    public static RouteGroupBuilder MapItemEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup($"{ApiRoutes.V1}/items").WithTags("Items");

        group.MapGet("/", (DemoStore store) =>
            Results.Ok(store.Items.Values.OrderBy(item => item.Id)));

        group.MapGet("/{id:int}", (int id, DemoStore store) =>
            store.Items.TryGetValue(id, out var item) ? Results.Ok(item) : Results.NotFound());

        group.MapPost("/", (ItemRequest request, DemoStore store) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { message = "Name is required." });
            }

            var id = store.NextItemId();
            var item = new Item(id, request.Name, request.Description ?? string.Empty);
            store.Items[id] = item;
            return Results.Created($"{ApiRoutes.V1}/items/{id}", item);
        });

        group.MapPut("/{id:int}", (int id, ItemRequest request, DemoStore store) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { message = "Name is required." });
            }

            if (!store.Items.ContainsKey(id))
            {
                return Results.NotFound();
            }

            var item = new Item(id, request.Name, request.Description ?? string.Empty);
            store.Items[id] = item;
            return Results.Ok(item);
        });

        group.MapDelete("/{id:int}", (int id, DemoStore store) =>
            store.Items.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

        return group;
    }
}
