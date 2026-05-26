using Microsoft.EntityFrameworkCore;
using Opc.Worker.Data;
using Opc.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Opc.Worker";
});

// Configure Database Connection
string connectionString = builder.Configuration.GetConnectionString("ConnectionSQLServer") 
    ?? throw new InvalidOperationException("Connection string 'ConnectionSQLServer' not found.");

builder.Services.AddDbContext<OpcWorkerDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register Hosted Services
builder.Services.AddHostedService<OpcBusinessLogicWorker>();

var host = builder.Build();
host.Run();
