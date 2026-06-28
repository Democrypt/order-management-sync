using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;

namespace OrderManagement.Infrastructure.GoogleSheets;

public sealed class MockGoogleSheetLogger : IGoogleSheetLogger
{
    private readonly string _logFilePath;
    private readonly ILogger<MockGoogleSheetLogger> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public MockGoogleSheetLogger(string logFilePath, ILogger<MockGoogleSheetLogger> logger)
    {
        _logFilePath = logFilePath;
        _logger = logger;
    }

    public async Task SendSyncLogAsync(SyncLogDto syncLog, CancellationToken cancellationToken)
    {
        var line = JsonSerializer.Serialize(syncLog, JsonOptions);
        await File.AppendAllTextAsync(_logFilePath, line + Environment.NewLine, cancellationToken);
        _logger.LogInformation("Sync log appended to mock Google Sheets log: {FilePath}", _logFilePath);
    }
}
