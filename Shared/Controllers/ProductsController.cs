using Microsoft.AspNetCore.Mvc;

namespace Shared.Controllers;

[ApiController]
[Route(ApiRoutes.V1 + "/products")]
[Produces("application/json")]
public sealed class ProductsController(DemoStore store) : ControllerBase
{
    /// <summary>Returns all products.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<Product>>(StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<Product>> GetAll() =>
        Ok(store.Products.Values.OrderBy(product => product.Id));

    /// <summary>Returns a product by ID.</summary>
    [HttpGet("{id:int}", Name = nameof(GetById))]
    [ProducesResponseType<Product>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<Product> GetById(int id) =>
        store.Products.TryGetValue(id, out var product) ? Ok(product) : NotFound();

    /// <summary>Creates a product.</summary>
    [HttpPost]
    [ProducesResponseType<Product>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<Product> Create(ProductRequest request)
    {
        if (!IsValid(request))
        {
            return BadRequest(new { message = "Name is required; price and stock must be zero or greater." });
        }

        var id = store.NextProductId();
        var product = new Product(id, request.Name, request.Price, request.Stock);
        store.Products[id] = product;
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    /// <summary>Replaces a product.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<Product>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<Product> Update(int id, ProductRequest request)
    {
        if (!IsValid(request))
        {
            return BadRequest(new { message = "Name is required; price and stock must be zero or greater." });
        }

        var product = new Product(id, request.Name, request.Price, request.Stock);
        while (store.Products.TryGetValue(id, out var existing))
        {
            if (store.Products.TryUpdate(id, product, existing))
            {
                return Ok(product);
            }
        }

        return NotFound();
    }

    /// <summary>Sets the stock quantity for a product.</summary>
    [HttpPatch("{id:int}/stock")]
    [ProducesResponseType<Product>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<Product> UpdateStock(int id, StockRequest request)
    {
        if (request.Quantity < 0)
        {
            return BadRequest(new { message = "Stock must be zero or greater." });
        }

        while (store.Products.TryGetValue(id, out var product))
        {
            var updated = product with { Stock = request.Quantity };
            if (store.Products.TryUpdate(id, updated, product))
            {
                return Ok(updated);
            }
        }

        return NotFound();
    }

    /// <summary>Deletes a product.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id) =>
        store.Products.TryRemove(id, out _) ? NoContent() : NotFound();

    private static bool IsValid(ProductRequest request) =>
        !string.IsNullOrWhiteSpace(request.Name) && request.Price >= 0 && request.Stock >= 0;
}
