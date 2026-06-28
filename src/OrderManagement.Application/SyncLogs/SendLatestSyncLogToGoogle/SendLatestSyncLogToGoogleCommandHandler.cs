using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;

namespace OrderManagement.Application.SyncLogs.SendLatestSyncLogToGoogle;

public sealed class SendLatestSyncLogToGoogleCommandHandler
{
    private readonly IAppDbContext _db;
    private readonly IGoogleSheetLogger _googleSheetLogger;
    private readonly ILogger<SendLatestSyncLogToGoogleCommandHandler> _logger;

    public SendLatestSyncLogToGoogleCommandHandler(
        IAppDbContext db,
        IGoogleSheetLogger googleSheetLogger,
        ILogger<SendLatestSyncLogToGoogleCommandHandler> logger)
    {
        _db = db;
        _googleSheetLogger = googleSheetLogger;
        _logger = logger;
    }

    public async Task<string> HandleAsync(CancellationToken cancellationToken)
    {
        var latestLog = await _db.SyncLogs
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestLog is null)
            return "NoLogFound";

        var dto = new SyncLogDto
        {
            Id = latestLog.Id,
            StartedAt = latestLog.StartedAt,
            FinishedAt = latestLog.FinishedAt,
            Status = latestLog.Status.ToString(),
            DocumentsReceived = latestLog.DocumentsReceived,
            DocumentsCreated = latestLog.DocumentsCreated,
            DocumentsUpdated = latestLog.DocumentsUpdated,
            DocumentsSkipped = latestLog.DocumentsSkipped,
            ErrorMessage = latestLog.ErrorMessage,
            GoogleSheetStatus = latestLog.GoogleSheetStatus
        };

        try
        {
            await _googleSheetLogger.SendSyncLogAsync(dto, cancellationToken);
            _logger.LogInformation("Latest sync log {Id} resent to Google Sheets", latestLog.Id);
            return "Sent";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resend latest sync log to Google Sheets");
            return "Failed";
        }
    }
}
