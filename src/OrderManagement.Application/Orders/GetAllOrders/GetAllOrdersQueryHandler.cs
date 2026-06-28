using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Application.Orders.GetAllOrders;

public sealed class GetAllOrdersQueryHandler
{
    private readonly IAppDbContext _db;

    public GetAllOrdersQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OrderResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        return await _db.Orders
            .AsNoTracking()
            .OrderBy(x => x.OrderNumber)
            .Select(x => new OrderResponse
            {
                Id = x.Id,
                OrderNumber = x.OrderNumber,
                ClientName = x.ClientName,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
