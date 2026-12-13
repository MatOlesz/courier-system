using Microsoft.EntityFrameworkCore;
using SenderService.Data;
using SenderService.Services;

var builder = WebApplication.CreateBuilder(args);

//Stały port 5001 dla modułu Nadawcy
builder.WebHost.UseUrls("http://localhost:5001");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//Połączenie z bazą sender_db w kontenerze PostgreSQL
var connectionString = "Host=localhost;Port=5432;Database=sender_db;Username=admin;Password=password";
builder.Services.AddDbContext<SenderDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton<KafkaProducerService>();

var app = builder.Build();

//Automatyczne utworzenie tabel w bazie przy starcie aplikacji
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SenderDbContext>();
    db.Database.EnsureCreated();
}

//Włączamy Swaggera (interfejs testowy w przeglądarce)
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();