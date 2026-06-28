namespace OrderManagement.Application.SyncLogs.GetSyncLogs;

public sealed class SyncLogResponse
{
    public Guid Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public string Status { get; set; } = null!;
    public int DocumentsReceived { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }
    public string? ErrorMessage { get; set; }
    public string? GoogleSheetStatus { get; set; }
}
