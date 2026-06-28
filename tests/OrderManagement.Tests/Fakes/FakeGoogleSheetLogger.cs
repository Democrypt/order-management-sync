using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;

namespace OrderManagement.Tests.Fakes;

public sealed class FakeGoogleSheetLogger : IGoogleSheetLogger
{
    public List<SyncLogDto> SentLogs { get; } = [];
    public bool ShouldFail { get; set; }

    public Task SendSyncLogAsync(SyncLogDto syncLog, CancellationToken cancellationToken)
    {
        if (ShouldFail)
            throw new InvalidOperationException("Google Sheets is unavailable");

        SentLogs.Add(syncLog);
        return Task.CompletedTask;
    }
}
