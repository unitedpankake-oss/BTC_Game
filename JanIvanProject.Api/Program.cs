using JanIvanProject.Api.Data;
using JanIvanProject.Api.Middleware;
using JanIvanProject.Api.Models.Config;
using JanIvanProject.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Configuration
// ---------------------------------------------------------------------------
builder.Services.Configure<BitcoinRpcSettings>(
    builder.Configuration.GetSection(BitcoinRpcSettings.SectionName));
builder.Services.Configure<LotterySettings>(
    builder.Configuration.GetSection(LotterySettings.SectionName));

// ---------------------------------------------------------------------------
// Database – PostgreSQL (switch to UseSqlServer if preferred)
// ---------------------------------------------------------------------------
builder.Services.AddDbContext<LotteryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("LotteryDb")));

// ---------------------------------------------------------------------------
// Application services
// ---------------------------------------------------------------------------
builder.Services.AddHttpClient<IBitcoinRpcService, BitcoinRpcService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IDrawService, DrawService>();
builder.Services.AddScoped<IPayoutService, PayoutService>();
builder.Services.AddHostedService<DrawSchedulerService>();

// ---------------------------------------------------------------------------
// ASP.NET Core
// ---------------------------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware pipeline
// ---------------------------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseMiddleware<RateLimitingMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();
