namespace OrderManagement.Application.Dtos;

public sealed class ExternalDocumentDto
{
    public string ExternalId { get; set; } = null!;
    public string OrderNumber { get; set; } = null!;
    public string DocumentType { get; set; } = null!;
    public string DocumentNumber { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime ExternalUpdatedAt { get; set; }
}
