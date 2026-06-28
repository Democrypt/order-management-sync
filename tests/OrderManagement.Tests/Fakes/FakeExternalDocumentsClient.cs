using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Dtos;

namespace OrderManagement.Tests.Fakes;

public sealed class FakeExternalDocumentsClient : IExternalDocumentsClient
{
    private readonly IReadOnlyList<ExternalDocumentDto> _documents;
    private readonly Exception? _exception;

    public FakeExternalDocumentsClient(IReadOnlyList<ExternalDocumentDto> documents)
    {
        _documents = documents;
    }

    public FakeExternalDocumentsClient(Exception exception)
    {
        _documents = [];
        _exception = exception;
    }

    public Task<IReadOnlyList<ExternalDocumentDto>> GetDocumentsAsync(CancellationToken cancellationToken)
    {
        if (_exception is not null)
            throw _exception;

        return Task.FromResult(_documents);
    }
}
