using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Documents.SyncDocuments;

public sealed class SyncDocumentsCommandHandler
{
    private static readonly SemaphoreSlim SyncLock = new(1, 1);

    private readonly IAppDbContext _db;
    private readonly IExternalDocumentsClient _externalClient;
    private readonly IGoogleSheetLogger _googleSheetLogger;
    private readonly ILogger<SyncDocumentsCommandHandler> _logger;

    public SyncDocumentsCommandHandler(
        IAppDbContext db,
        IExternalDocumentsClient externalClient,
        IGoogleSheetLogger googleSheetLogger,
        ILogger<SyncDocumentsCommandHandler> logger)
    {
        _db = db;
        _externalClient = externalClient;
        _googleSheetLogger = googleSheetLogger;
        _logger = logger;
    }

    public async Task<SyncDocumentsResult> HandleAsync(CancellationToken cancellationToken)
    {
        await SyncLock.WaitAsync(cancellationToken);

        try
        {
            return await RunSyncAsync(cancellationToken);
        }
        finally
        {
            SyncLock.Release();
        }
    }

    private async Task<SyncDocumentsResult> RunSyncAsync(CancellationToken cancellationToken)
    {
        var startedAt = DateTime.UtcNow;
        _logger.LogInformation("Document sync started at {StartedAt}", startedAt);

        IReadOnlyList<ExternalDocumentDto> externalDocuments;

        try
        {
            externalDocuments = await _externalClient.GetDocumentsAsync(cancellationToken);
            _logger.LogInformation("Received {Count} documents from external source", externalDocuments.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve documents from external source");

            var failedLog = new SyncLog
            {
                Id = Guid.NewGuid(),
                StartedAt = startedAt,
                FinishedAt = DateTime.UtcNow,
                Status = SyncStatus.Failed,
                ErrorMessage = ex.Message
            };

            _db.SyncLogs.Add(failedLog);
            await _db.SaveChangesAsync(cancellationToken);

            return new SyncDocumentsResult
            {
                Status = SyncStatus.Failed.ToString(),
                ErrorMessage = ex.Message
            };
        }

        int created = 0, updated = 0, skipped = 0;
        bool hasPartialFailure = false;

        var externalIds = externalDocuments
            .Select(x => x.ExternalId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        var orderNumbers = externalDocuments
            .Select(x => x.OrderNumber)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct()
            .ToList();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var existingDocuments = await _db.ExternalDocuments
                .Where(x => externalIds.Contains(x.ExternalId))
                .ToDictionaryAsync(x => x.ExternalId, cancellationToken);

            var existingOrderNumbers = (await _db.Orders
                .AsNoTracking()
                .Where(x => orderNumbers.Contains(x.OrderNumber))
                .Select(x => x.OrderNumber)
                .ToListAsync(cancellationToken))
                .ToHashSet();

            var utcNow = DateTime.UtcNow;

            foreach (var dto in externalDocuments)
            {
                if (!IsValid(dto))
                {
                    _logger.LogWarning("Skipping invalid document ExternalId={ExternalId}", dto.ExternalId);
                    skipped++;
                    hasPartialFailure = true;
                    continue;
                }

                if (!existingOrderNumbers.Contains(dto.OrderNumber))
                {
                    _logger.LogWarning(
                        "Skipping document ExternalId={ExternalId}: unknown OrderNumber={OrderNumber}",
                        dto.ExternalId, dto.OrderNumber);
                    skipped++;
                    continue;
                }

                if (!Enum.TryParse<DocumentType>(dto.DocumentType, out var docType))
                {
                    _logger.LogWarning("Skipping document ExternalId={ExternalId}: unknown DocumentType={DocumentType}",
                        dto.ExternalId, dto.DocumentType);
                    skipped++;
                    hasPartialFailure = true;
                    continue;
                }

                if (!Enum.TryParse<DocumentStatus>(dto.Status, out var docStatus))
                {
                    _logger.LogWarning("Skipping document ExternalId={ExternalId}: unknown Status={Status}",
                        dto.ExternalId, dto.Status);
                    skipped++;
                    hasPartialFailure = true;
                    continue;
                }

                if (existingDocuments.TryGetValue(dto.ExternalId, out var existing))
                {
                    if (existing.Status != docStatus
                        || existing.Amount != dto.Amount
                        || existing.ExternalUpdatedAt != dto.ExternalUpdatedAt)
                    {
                        existing.Status = docStatus;
                        existing.Amount = dto.Amount;
                        existing.ExternalUpdatedAt = dto.ExternalUpdatedAt;
                        existing.UpdatedAt = utcNow;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
                else
                {
                    var document = new ExternalDocument
                    {
                        Id = Guid.NewGuid(),
                        ExternalId = dto.ExternalId,
                        OrderNumber = dto.OrderNumber,
                        DocumentType = docType,
                        DocumentNumber = dto.DocumentNumber,
                        Amount = dto.Amount,
                        Currency = dto.Currency,
                        Status = docStatus,
                        ExternalUpdatedAt = dto.ExternalUpdatedAt,
                        CreatedAt = utcNow
                    };
                    _db.ExternalDocuments.Add(document);
                    created++;
                }
            }

            var syncStatus = hasPartialFailure
                ? SyncStatus.PartialSuccess
                : SyncStatus.Success;

            var syncLog = new SyncLog
            {
                Id = Guid.NewGuid(),
                StartedAt = startedAt,
                FinishedAt = DateTime.UtcNow,
                Status = syncStatus,
                DocumentsReceived = externalDocuments.Count,
                DocumentsCreated = created,
                DocumentsUpdated = updated,
                DocumentsSkipped = skipped
            };

            _db.SyncLogs.Add(syncLog);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Document sync finished. Received={Received}, Created={Created}, Updated={Updated}, Skipped={Skipped}",
                externalDocuments.Count, created, updated, skipped);

            string googleSheetStatus;
            try
            {
                var syncLogDto = MapToDto(syncLog);
                await _googleSheetLogger.SendSyncLogAsync(syncLogDto, cancellationToken);
                googleSheetStatus = "Sent";
                _logger.LogInformation("Sync log sent to Google Sheets");
            }
            catch (Exception ex)
            {
                googleSheetStatus = "Failed";
                _logger.LogError(ex, "Failed to send sync log to Google Sheets");
            }

            syncLog.GoogleSheetStatus = googleSheetStatus;
            await _db.SaveChangesAsync(cancellationToken);

            return new SyncDocumentsResult
            {
                Status = syncStatus.ToString(),
                DocumentsReceived = externalDocuments.Count,
                DocumentsCreated = created,
                DocumentsUpdated = updated,
                DocumentsSkipped = skipped,
                GoogleSheetStatus = googleSheetStatus
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Sync failed during database operations");
            throw;
        }
    }

    private static bool IsValid(ExternalDocumentDto dto) =>
        !string.IsNullOrWhiteSpace(dto.ExternalId)
        && !string.IsNullOrWhiteSpace(dto.OrderNumber)
        && !string.IsNullOrWhiteSpace(dto.DocumentType)
        && !string.IsNullOrWhiteSpace(dto.DocumentNumber)
        && !string.IsNullOrWhiteSpace(dto.Currency)
        && !string.IsNullOrWhiteSpace(dto.Status);

    private static SyncLogDto MapToDto(SyncLog log) => new()
    {
        Id = log.Id,
        StartedAt = log.StartedAt,
        FinishedAt = log.FinishedAt,
        Status = log.Status.ToString(),
        DocumentsReceived = log.DocumentsReceived,
        DocumentsCreated = log.DocumentsCreated,
        DocumentsUpdated = log.DocumentsUpdated,
        DocumentsSkipped = log.DocumentsSkipped,
        ErrorMessage = log.ErrorMessage,
        GoogleSheetStatus = log.GoogleSheetStatus
    };
}
