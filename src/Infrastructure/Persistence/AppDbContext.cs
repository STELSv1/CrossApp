using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// DbContext: одиниця роботи з БД. Реєструється як Scoped (один екземпляр на HTTP-запит).
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRow>(o =>
        {
            o.HasKey(x => x.Id);
            o.Property(x => x.Id).HasMaxLength(32);
            o.Property(x => x.CustomerId).IsRequired().HasMaxLength(50);
            o.Property(x => x.Status).IsRequired().HasMaxLength(20);
            o.HasMany(x => x.Lines)
             .WithOne(l => l.Order)
             .HasForeignKey(l => l.OrderId)
             .OnDelete(DeleteBehavior.Cascade);   // видалили замовлення — зникли його рядки
        });

        modelBuilder.Entity<OrderLineRow>(l =>
        {
            l.HasKey(x => x.Id);
            l.Property(x => x.OrderId).IsRequired().HasMaxLength(32);
            l.Property(x => x.ProductId).IsRequired().HasMaxLength(50);
            l.Property(x => x.Name).IsRequired().HasMaxLength(200);
            l.Property(x => x.Price).IsRequired();
            l.Property(x => x.Quantity).IsRequired();
        });
    }
}
