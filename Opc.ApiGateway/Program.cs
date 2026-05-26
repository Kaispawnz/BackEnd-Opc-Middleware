using Microsoft.EntityFrameworkCore;
using Opc.ApiGateway.Data;
using Opc.ApiGateway.Hubs;
using Opc.ApiGateway.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers().AddNewtonsoftJson();

// Configure EF Core DbContext
string connectionString = builder.Configuration.GetConnectionString("ConnectionSQLServer") 
    ?? throw new InvalidOperationException("Connection string 'ConnectionSQLServer' not found.");
builder.Services.AddDbContext<OpcGatewayDbContext>(options =>
    options.UseSqlServer(connectionString));

// Register Services
builder.Services.AddSingleton<TagAliasService>();

// Add SignalR
builder.Services.AddSignalR();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .SetIsOriginAllowed(_ => true) // allows any origin
              .AllowCredentials();
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || true) // Enable swagger in all envs for ease of development/testing
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("CorsPolicy");

app.UseAuthorization();

app.MapControllers();
app.MapHub<OpcHub>("/opcHub");

app.Run();
