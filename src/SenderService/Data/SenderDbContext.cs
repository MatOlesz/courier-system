using Microsoft.EntityFrameworkCore;
using SenderService.Models;

namespace SenderService.Data;

//Klasa łącząca kod C# z bazą PostgreSQL (sender_db)
public class SenderDbContext : DbContext
{
    public SenderDbContext(DbContextOptions<SenderDbContext> options) : base(options)
    {
    }

    //Reprezentuje tabelę Shipments w bazie danych
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
}