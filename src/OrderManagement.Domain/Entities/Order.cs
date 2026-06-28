namespace OrderManagement.Domain.Entities;

public sealed class Order
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = null!;
    public string ClientName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
