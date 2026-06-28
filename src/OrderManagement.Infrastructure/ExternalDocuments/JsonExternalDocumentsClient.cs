using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;

namespace OrderManagement.Infrastructure.ExternalDocuments;

public sealed class JsonExternalDocumentsClient : IExternalDocumentsClient
{
    private readonly string _filePath;
    private readonly ILogger<JsonExternalDocumentsClient> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public JsonExternalDocumentsClient(string filePath, ILogger<JsonExternalDocumentsClient> logger)
    {
        _filePath = filePath;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ExternalDocumentDto>> GetDocumentsAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            throw new FileNotFoundException($"External documents file not found: {_filePath}");

        _logger.LogInformation("Reading external documents from {FilePath}", _filePath);

        await using var stream = File.OpenRead(_filePath);
        var documents = await JsonSerializer.DeserializeAsync<List<ExternalDocumentDto>>(
            stream, JsonOptions, cancellationToken);

        return documents ?? [];
    }
}
