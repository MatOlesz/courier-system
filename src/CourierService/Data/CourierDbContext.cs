using CourierService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourierService.Data;

public class CourierDbContext : DbContext
{
    public CourierDbContext(DbContextOptions<CourierDbContext> options) : base(options)
    {
    }

    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
}