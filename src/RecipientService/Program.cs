using Microsoft.EntityFrameworkCore;
using RecipientService.Data;
using RecipientService.Services;

var builder = WebApplication.CreateBuilder(args);

//Stały port 5003 dla modułu Odbiorcy
builder.WebHost.UseUrls("http://localhost:5003");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//Połączenie z bazą recipient_db
var connectionString = "Host=localhost;Port=5432;Database=recipient_db;Username=admin;Password=password";
builder.Services.AddDbContext<RecipientDbContext>(options =>
    options.UseNpgsql(connectionString));

//Rejestracja konsumenta Kafki jako usługę działającą w tle
builder.Services.AddHostedService<KafkaConsumerService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RecipientDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();