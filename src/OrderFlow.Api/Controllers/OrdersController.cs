using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(
    AppDbContext db,
    TenantContext tenantContext,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        var order = new Order
        {
            TenantId = tenantContext.TenantId,
            Reference = request.Reference,
            CreatedBy = currentUser.UserId ?? "unknown"
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .Select(o => new OrderDto(o.Id, o.TenantId, o.Reference, o.CreatedBy))
            .ToListAsync(ct);

        return Ok(orders);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    // BREAK: Database.SqlQueryRaw bypasses EF Core Global Query Filters
    [HttpGet("raw-trap")]
    public async Task<IActionResult> GetRawTrap(CancellationToken ct)
    {
        var leakedOrders = await db.Database
            .SqlQueryRaw<OrderDto>("SELECT Id, TenantId, Reference, CreatedBy FROM Orders")
            .ToListAsync(ct);

        return Ok(leakedOrders);
    }

    // FIX: Parameterized SqlQuery enforcing explicit TenantId predicate
    [HttpGet("raw-safe")]
    public async Task<IActionResult> GetRawSafe(CancellationToken ct)
    {
        var safeOrders = await db.Database
            .SqlQuery<OrderDto>(
                $"SELECT Id, TenantId, Reference, CreatedBy FROM Orders WHERE TenantId = {tenantContext.TenantId}")
            .ToListAsync(ct);

        return Ok(safeOrders);
    }
}

public sealed record CreateOrderRequest(string Reference);