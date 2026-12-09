// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/AppDbContext.cs
using ArchitecturePatternsToolkit.Application.Interfaces;
using ArchitecturePatternsToolkit.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext used by the optional SqlServer persistence profile.
/// It maps order lines and the Money value object instead of discarding them.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Order> Orders => Set<Order>();

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        await SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.CustomerId).IsRequired();
            entity.Property(order => order.CreatedAt).IsRequired();
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
            entity.Ignore(order => order.TotalAmount);

            entity.OwnsMany(order => order.Items, items =>
            {
                items.WithOwner().HasForeignKey("OrderId");
                items.Property<int>("Id");
                items.HasKey("Id");
                items.Property(item => item.ProductId).IsRequired();
                items.Property(item => item.Quantity).IsRequired();
                items.Ignore(item => item.LineTotal);
                items.UsePropertyAccessMode(PropertyAccessMode.Field);

                items.OwnsOne(item => item.UnitPrice, price =>
                {
                    price.Property(money => money.Amount)
                        .HasColumnName("UnitPrice")
                        .HasPrecision(18, 2);
                    price.Property(money => money.Currency)
                        .HasColumnName("Currency")
                        .HasMaxLength(3);
                });
            });
        });
    }
}
