using OrderManagement.Domain.Enums;

namespace OrderManagement.Domain.Entities;

public sealed class ExternalDocument
{
    public Guid Id { get; set; }

    public string ExternalId { get; set; } = null!;
    public string OrderNumber { get; set; } = null!;

    public DocumentType DocumentType { get; set; }
    public string DocumentNumber { get; set; } = null!;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public DocumentStatus Status { get; set; }

    public DateTime ExternalUpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
