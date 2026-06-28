using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Documents.SyncDocuments;
using OrderManagement.Application.SyncLogs.GetSyncLogs;
using OrderManagement.Application.SyncLogs.SendLatestSyncLogToGoogle;

namespace OrderManagement.Api.Controllers;

[ApiController]
[Route("api/sync")]
public sealed class SyncController : ControllerBase
{
    private readonly SyncDocumentsCommandHandler _syncHandler;
    private readonly GetSyncLogsQueryHandler _getLogsHandler;
    private readonly SendLatestSyncLogToGoogleCommandHandler _sendToGoogleHandler;

    public SyncController(
        SyncDocumentsCommandHandler syncHandler,
        GetSyncLogsQueryHandler getLogsHandler,
        SendLatestSyncLogToGoogleCommandHandler sendToGoogleHandler)
    {
        _syncHandler = syncHandler;
        _getLogsHandler = getLogsHandler;
        _sendToGoogleHandler = sendToGoogleHandler;
    }

    [HttpPost("documents")]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        var result = await _syncHandler.HandleAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs(CancellationToken cancellationToken)
    {
        var logs = await _getLogsHandler.HandleAsync(cancellationToken);
        return Ok(logs);
    }

    [HttpPost("logs/latest/send-to-google")]
    public async Task<IActionResult> SendLatestToGoogle(CancellationToken cancellationToken)
    {
        var status = await _sendToGoogleHandler.HandleAsync(cancellationToken);
        return Ok(new { status });
    }
}
