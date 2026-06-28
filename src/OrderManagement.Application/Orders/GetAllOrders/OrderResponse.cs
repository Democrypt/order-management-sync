namespace OrderManagement.Application.Orders.GetAllOrders;

public sealed class OrderResponse
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = null!;
    public string ClientName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
