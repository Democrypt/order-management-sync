namespace OrderManagement.Application.Documents.SyncDocuments;

public sealed class SyncDocumentsResult
{
    public string Status { get; set; } = null!;
    public int DocumentsReceived { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }
    public string? GoogleSheetStatus { get; set; }
    public string? ErrorMessage { get; set; }
}
