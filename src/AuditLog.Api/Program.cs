using AuditLog.Api.Data;
using Microsoft.EntityFrameworkCore;
using AuditLog.Api.Interfaces;
using AuditLog.Api.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Environment.EnvironmentName = "Development";
builder.Services.AddControllers();
builder.Services.AddScoped<IAuditEventService, AuditEventService>();
builder.Services.AddScoped<AuditExportSigningService>();
builder.Services.AddDbContext<AuditLogDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.Run();