namespace OrderManagement.Application.Documents.GetOrderDocuments;

public sealed class ExternalDocumentResponse
{
    public Guid Id { get; set; }
    public string ExternalId { get; set; } = null!;
    public string OrderNumber { get; set; } = null!;
    public string DocumentType { get; set; } = null!;
    public string DocumentNumber { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime ExternalUpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
