using Microsoft.EntityFrameworkCore;
using tsa.Abst;
using tsa.Service;
using tsa.Data;
using tsa.tools;
using tsa.Worker;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
builder.Services.AddOpenApi();

var conn = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(conn))
{
    throw new InvalidOperationException("DB connection string is missing.");
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(conn));

}

builder.Services.AddHttpClient<IJobListingSource, JobSourcer>(client =>
{
    client.BaseAddress = new Uri("https://api.ouedkniss.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.Configure<TelegramOptions>(
    builder.Configuration.GetSection("Telegram"));
    
builder.Services.AddHttpClient<ITelegramNotifier, TelegramNotifier>(client =>
{
    client.BaseAddress = new Uri("https://api.telegram.org/");
});

builder.Services.AddSingleton<Parser>();

builder.Services.AddHostedService<JobPollWorker>();


var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

