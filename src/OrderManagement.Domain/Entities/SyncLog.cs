using OrderManagement.Domain.Enums;

namespace OrderManagement.Domain.Entities;

public sealed class SyncLog
{
    public Guid Id { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }

    public SyncStatus Status { get; set; }

    public int DocumentsReceived { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }

    public string? ErrorMessage { get; set; }
    public string? GoogleSheetStatus { get; set; }
}
