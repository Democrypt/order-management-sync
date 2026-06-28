using OrderManagement.Application.Dtos;

namespace OrderManagement.Application.Abstractions;

public interface IGoogleSheetLogger
{
    Task SendSyncLogAsync(SyncLogDto syncLog, CancellationToken cancellationToken);
}
