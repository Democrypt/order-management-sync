using OrderManagement.Application.Dtos;

namespace OrderManagement.Application.Abstractions;

public interface IExternalDocumentsClient
{
    Task<IReadOnlyList<ExternalDocumentDto>> GetDocumentsAsync(CancellationToken cancellationToken);
}
