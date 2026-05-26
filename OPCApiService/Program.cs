
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OPCApiService.Hubs;
using OPCApiService.Services;
using System.Text;

namespace OPCApiService
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            // =============================================
            // 1) LOAD CONFIG
            // =============================================
            var jwtKey = builder.Configuration["Jwt:Key"] ?? "DEV-SECRET-KEY";
            var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "opc-api";
            var bridgeBaseUrl = builder.Configuration["Services:BridgeBaseUrl"] ?? "http://localhost:5011/";

            // =============================================
            // 2) ADD SERVICES
            // =============================================

            // CORS
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowAnyOrigin();
                });
            });

            // Controllers
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                });

            // Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // SignalR
            builder.Services.AddSignalR();

            // HttpClient (to OPCBridgeService)
            builder.Services.AddHttpClient<OpcBridgeClient>(c =>
            {
                c.BaseAddress = new Uri(bridgeBaseUrl);
            });

            builder.Services.AddHttpClient<OpcBridgeAdminClient>(c =>
            {
                c.BaseAddress = new Uri(bridgeBaseUrl);
            });

            // JWT Authentication
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtIssuer,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                    };
                });

            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "OPC API", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Insert JWT token below",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }});

                // Add Custom Header Filter
                c.OperationFilter<OPCApiService.Helpers.OpcChannelHeaderFilter>();

                // Include XML Comments
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                c.IncludeXmlComments(xmlPath);
            });

            // Authorization
            builder.Services.AddAuthorization();

            // Custom Services
            builder.Services.AddSingleton<TagAliasService>();
            builder.Services.AddSingleton<UserService>();
            builder.Services.AddSingleton<JwtService>();

            // =============================================
            // 3) BUILD APP
            // =============================================
            var app = builder.Build();

            // =============================================
            // 4) MIDDLEWARE PIPELINE
            // =============================================
            if (app.Environment.IsDevelopment() || true)
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseRouting();
            app.UseCors();

            //app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            // Controllers
            app.MapControllers();

            // =============================================
            // STATIC FILES (Host Web Client)
            // =============================================
            // Look for ../Web (Dev) or ./Web (Deployment)
            var webPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "Web");
            if (!Directory.Exists(webPath))
            {
                webPath = Path.Combine(Directory.GetCurrentDirectory(), "Web");
            }

            if (Directory.Exists(webPath))
            {
                var fileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.GetFullPath(webPath));
                
                // 1. Default Files (index.html)
                app.UseDefaultFiles(new DefaultFilesOptions
                {
                    FileProvider = fileProvider,
                    RequestPath = ""
                });

                // 2. Static Files
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = fileProvider,
                    RequestPath = ""
                });

                Console.WriteLine($"[INFO] Serving Static Files from: {Path.GetFullPath(webPath)}");
            }
            else
            {
                Console.WriteLine($"[WARN] Web Client path not found: {webPath}");
            }

            // SignalR Hub
            app.MapHub<OpcHub>("/opcHub");

            app.Run();
        }
    }
}
