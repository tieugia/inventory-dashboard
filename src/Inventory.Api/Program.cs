using Inventory.Api;
using Inventory.Application;
using Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddPresentation();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.UsePresentation();

await app.Services.InitializeDatabaseAsync(seed: app.Configuration.GetValue("Seed:Enabled", true));

app.Run();

public partial class Program;
