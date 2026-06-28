using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.Documents.GetOrderDocuments;
using OrderManagement.Application.Documents.SyncDocuments;
using OrderManagement.Application.Orders.GetAllOrders;
using OrderManagement.Application.SyncLogs.GetSyncLogs;
using OrderManagement.Application.SyncLogs.SendLatestSyncLogToGoogle;
using OrderManagement.Infrastructure.ExternalDocuments;
using OrderManagement.Infrastructure.GoogleSheets;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "order-management.db");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

var externalDocumentsFile = Path.Combine(builder.Environment.ContentRootPath, "external-documents.json");
var googleSheetLogFile = Path.Combine(builder.Environment.ContentRootPath, "google-sheet-log.jsonl");

builder.Services.AddScoped<IExternalDocumentsClient>(sp =>
    new JsonExternalDocumentsClient(
        externalDocumentsFile,
        sp.GetRequiredService<ILogger<JsonExternalDocumentsClient>>()));

builder.Services.AddScoped<IGoogleSheetLogger>(sp =>
    new MockGoogleSheetLogger(
        googleSheetLogFile,
        sp.GetRequiredService<ILogger<MockGoogleSheetLogger>>()));

builder.Services.AddScoped<SyncDocumentsCommandHandler>();
builder.Services.AddScoped<GetAllOrdersQueryHandler>();
builder.Services.AddScoped<GetOrderDocumentsQueryHandler>();
builder.Services.AddScoped<GetSyncLogsQueryHandler>();
builder.Services.AddScoped<SendLatestSyncLogToGoogleCommandHandler>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(db);
}

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.MapControllers();
app.Run();

public partial class Program { }
