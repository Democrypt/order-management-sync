using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Infrastructure.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.MigrateAsync();

        if (await db.Orders.AnyAsync())
            return;

        var orders = new[]
        {
            new Order { Id = Guid.NewGuid(), OrderNumber = "ORD-001", ClientName = "Acme Corp", CreatedAt = DateTime.UtcNow.AddDays(-30) },
            new Order { Id = Guid.NewGuid(), OrderNumber = "ORD-002", ClientName = "Beta LLC", CreatedAt = DateTime.UtcNow.AddDays(-20) },
            new Order { Id = Guid.NewGuid(), OrderNumber = "ORD-003", ClientName = "Gamma GmbH", CreatedAt = DateTime.UtcNow.AddDays(-10) },
        };

        db.Orders.AddRange(orders);
        await db.SaveChangesAsync();
    }
}
