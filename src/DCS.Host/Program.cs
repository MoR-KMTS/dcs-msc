using DCS.Host;
using DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;
using DCS.Host.Seeding;
using DCS.Infrastructure;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMscPersistence(
    builder.Configuration.GetConnectionString("Msc")
        ?? throw new InvalidOperationException("Connection string 'Msc' is not configured."));

builder.Services.AddMscApplication();

// Serialize enums (e.g. GatePrimitive) as their names: "NofN" instead of 2.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new
JsonStringEnumConverter()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMscMigrationsAsync();

    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<MscSeeder>();
    await seeder.SeedAsync();
}

app.MapGet("/", () => "MSC Persistence API");
app.MapGetWorkflowDefinitionByCode();   // ← GET /workflows/{code}

app.Run();