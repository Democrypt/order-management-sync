using Microsoft.Extensions.Logging.Abstractions;
using OrderManagement.Application.Documents.SyncDocuments;
using OrderManagement.Application.Dtos;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;
using OrderManagement.Tests.Fakes;
using OrderManagement.Tests.Helpers;

namespace OrderManagement.Tests;

public sealed class SyncDocumentsCommandHandlerTests
{
    private static ExternalDocumentDto MakeDto(string externalId, string orderNumber,
        string status = "Created", decimal amount = 100m, string docType = "Invoice",
        DateTime? updatedAt = null) => new()
    {
        ExternalId = externalId,
        OrderNumber = orderNumber,
        DocumentType = docType,
        DocumentNumber = $"DOC-{externalId}",
        Amount = amount,
        Currency = "USD",
        Status = status,
        ExternalUpdatedAt = updatedAt ?? new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    private static Order MakeOrder(string orderNumber) => new()
    {
        Id = Guid.NewGuid(),
        OrderNumber = orderNumber,
        ClientName = "Test Client",
        CreatedAt = DateTime.UtcNow
    };

    // Test 1: Repeated sync with same data does not create duplicates
    [Fact]
    public async Task RepeatSync_SameData_DoesNotCreateDuplicates()
    {
        await using var db = TestDbContextFactory.Create();
        db.Orders.Add(MakeOrder("ORD-001"));
        await db.SaveChangesAsync();

        var dto = MakeDto("EXT-001", "ORD-001");
        var client = new FakeExternalDocumentsClient([dto]);
        var googleLogger = new FakeGoogleSheetLogger();
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        await handler.HandleAsync(CancellationToken.None);
        await handler.HandleAsync(CancellationToken.None);

        Assert.Equal(1, db.ExternalDocuments.Count());
    }

    // Test 2: New external document is created
    [Fact]
    public async Task NewDocument_IsCreated()
    {
        await using var db = TestDbContextFactory.Create();
        db.Orders.Add(MakeOrder("ORD-001"));
        await db.SaveChangesAsync();

        var dto = MakeDto("EXT-001", "ORD-001");
        var client = new FakeExternalDocumentsClient([dto]);
        var googleLogger = new FakeGoogleSheetLogger();
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.Equal(1, result.DocumentsCreated);
        Assert.Equal(1, db.ExternalDocuments.Count());
        Assert.Equal("EXT-001", db.ExternalDocuments.Single().ExternalId);
    }

    // Test 3: Changed external status updates internal document
    [Fact]
    public async Task ChangedStatus_UpdatesExistingDocument()
    {
        await using var db = TestDbContextFactory.Create();
        db.Orders.Add(MakeOrder("ORD-001"));
        await db.SaveChangesAsync();

        var originalDto = MakeDto("EXT-001", "ORD-001", status: "Created",
            updatedAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var client1 = new FakeExternalDocumentsClient([originalDto]);
        var handler1 = new SyncDocumentsCommandHandler(
            db, client1, new FakeGoogleSheetLogger(), NullLogger<SyncDocumentsCommandHandler>.Instance);
        await handler1.HandleAsync(CancellationToken.None);

        var updatedDto = MakeDto("EXT-001", "ORD-001", status: "Signed",
            updatedAt: new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        var client2 = new FakeExternalDocumentsClient([updatedDto]);
        var handler2 = new SyncDocumentsCommandHandler(
            db, client2, new FakeGoogleSheetLogger(), NullLogger<SyncDocumentsCommandHandler>.Instance);
        var result = await handler2.HandleAsync(CancellationToken.None);

        Assert.Equal(1, result.DocumentsUpdated);
        Assert.Equal(DocumentStatus.Signed, db.ExternalDocuments.Single().Status);
    }

    // Test 4: Document with nonexistent order is skipped
    [Fact]
    public async Task UnknownOrder_DocumentIsSkipped()
    {
        await using var db = TestDbContextFactory.Create();

        var dto = MakeDto("EXT-001", "ORD-UNKNOWN");
        var client = new FakeExternalDocumentsClient([dto]);
        var googleLogger = new FakeGoogleSheetLogger();
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.Equal(1, result.DocumentsSkipped);
        Assert.Equal(0, db.ExternalDocuments.Count());
    }

    // Test 5: External source error creates Failed SyncLog
    [Fact]
    public async Task ExternalSourceError_CreatesFailed_SyncLog()
    {
        await using var db = TestDbContextFactory.Create();

        var client = new FakeExternalDocumentsClient(new HttpRequestException("Connection refused"));
        var googleLogger = new FakeGoogleSheetLogger();
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.Equal("Failed", result.Status);
        var log = db.SyncLogs.Single();
        Assert.Equal(SyncStatus.Failed, log.Status);
        Assert.Contains("Connection refused", log.ErrorMessage);
    }

    // Test 6: Successful sync calls IGoogleSheetLogger
    [Fact]
    public async Task SuccessfulSync_CallsGoogleSheetLogger()
    {
        await using var db = TestDbContextFactory.Create();
        db.Orders.Add(MakeOrder("ORD-001"));
        await db.SaveChangesAsync();

        var dto = MakeDto("EXT-001", "ORD-001");
        var client = new FakeExternalDocumentsClient([dto]);
        var googleLogger = new FakeGoogleSheetLogger();
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        await handler.HandleAsync(CancellationToken.None);

        Assert.Single(googleLogger.SentLogs);
    }

    // Test 7: Google Sheets error does not rollback saved documents
    [Fact]
    public async Task GoogleSheetsError_DoesNotRollbackDocuments()
    {
        await using var db = TestDbContextFactory.Create();
        db.Orders.Add(MakeOrder("ORD-001"));
        await db.SaveChangesAsync();

        var dto = MakeDto("EXT-001", "ORD-001");
        var client = new FakeExternalDocumentsClient([dto]);
        var googleLogger = new FakeGoogleSheetLogger { ShouldFail = true };
        var handler = new SyncDocumentsCommandHandler(
            db, client, googleLogger, NullLogger<SyncDocumentsCommandHandler>.Instance);

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.Equal(1, db.ExternalDocuments.Count());
        Assert.Equal("Failed", result.GoogleSheetStatus);
        Assert.Equal(1, result.DocumentsCreated);
    }
}
