using Microsoft.EntityFrameworkCore;
using RecipientService.Models;

namespace RecipientService.Data;

public class RecipientDbContext : DbContext
{
    public RecipientDbContext(DbContextOptions<RecipientDbContext> options) : base(options)
    {
    }

    public DbSet<TrackingHistoryItem> TrackingHistory => Set<TrackingHistoryItem>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
}