using Microsoft.EntityFrameworkCore;
using Vespera.Infrastructure.Data;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register the Vespera Relational Database Infrastructure Layer
builder.Services.AddDbContext<VesperaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 1. Add this near your other builder services (above builder.Build())
builder.Services.AddSignalR();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();
// 2. Add this right near your MapControllers() step to expose the gateway endpoint
app.MapHub<Vespera.Api.Hubs.SubscriptionHub>("/hubs/subscription");
app.MapControllers();

app.Run();
