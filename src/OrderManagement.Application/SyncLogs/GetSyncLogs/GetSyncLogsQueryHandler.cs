using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Application.SyncLogs.GetSyncLogs;

public sealed class GetSyncLogsQueryHandler
{
    private readonly IAppDbContext _db;

    public GetSyncLogsQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SyncLogResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        return await _db.SyncLogs
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAt)
            .Take(50)
            .Select(x => new SyncLogResponse
            {
                Id = x.Id,
                StartedAt = x.StartedAt,
                FinishedAt = x.FinishedAt,
                Status = x.Status.ToString(),
                DocumentsReceived = x.DocumentsReceived,
                DocumentsCreated = x.DocumentsCreated,
                DocumentsUpdated = x.DocumentsUpdated,
                DocumentsSkipped = x.DocumentsSkipped,
                ErrorMessage = x.ErrorMessage,
                GoogleSheetStatus = x.GoogleSheetStatus
            })
            .ToListAsync(cancellationToken);
    }
}
