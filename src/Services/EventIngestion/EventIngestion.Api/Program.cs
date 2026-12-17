using AccessHub.BuildingBlocks.Infrastructure.Auth;
using AccessHub.BuildingBlocks.Infrastructure.Persistence;
using AccessHub.BuildingBlocks.Infrastructure.Web;
using AccessHub.EventIngestion.Api.Endpoints;
using AccessHub.EventIngestion.Application;
using AccessHub.EventIngestion.Infrastructure;
using AccessHub.EventIngestion.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddAccessHubWebDefaults();
builder.AddAccessHubAuthentication().AddSiteApiKeyAuthentication();
builder.Services.AddEventIngestionApplication();
builder.AddEventIngestionInfrastructure();

var app = builder.Build();

if (await app.ApplyMigrationsAsync<IngestionDbContext>(args))
{
    return;
}

app.UseAccessHubWebDefaults();

app.MapDefaultEndpoints();
app.MapIngestionEndpoints();

await app.RunAsync();

/// <summary>Entry point; partial so integration tests can reference it from WebApplicationFactory.</summary>
public partial class Program;
