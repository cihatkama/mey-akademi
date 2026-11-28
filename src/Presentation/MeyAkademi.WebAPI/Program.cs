using MeyAkademi.Application;
using MeyAkademi.Infrastructure;
using MeyAkademi.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Katman servis kayıtları (Clean Architecture Dependency Injection)
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
