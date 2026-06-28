using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Application.Documents.GetOrderDocuments;

public sealed class GetOrderDocumentsQueryHandler
{
    private readonly IAppDbContext _db;

    public GetOrderDocumentsQueryHandler(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ExternalDocumentResponse>> HandleAsync(
        string orderNumber,
        CancellationToken cancellationToken)
    {
        return await _db.ExternalDocuments
            .AsNoTracking()
            .Where(x => x.OrderNumber == orderNumber)
            .OrderBy(x => x.DocumentType)
            .ThenBy(x => x.DocumentNumber)
            .Select(x => new ExternalDocumentResponse
            {
                Id = x.Id,
                ExternalId = x.ExternalId,
                OrderNumber = x.OrderNumber,
                DocumentType = x.DocumentType.ToString(),
                DocumentNumber = x.DocumentNumber,
                Amount = x.Amount,
                Currency = x.Currency,
                Status = x.Status.ToString(),
                ExternalUpdatedAt = x.ExternalUpdatedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
