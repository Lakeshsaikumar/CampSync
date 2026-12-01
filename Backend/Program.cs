
using Backend.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CampSync API",
        Version = "v1"
    });
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("CampSync")
    )
);

var jwtKey = builder.Configuration["JwtSettings:Key"];
var jwtIssuer = builder.Configuration["JwtSettings:Issuer"];
var jwtAudience = builder.Configuration["JwtSettings:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey) ||
    string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "JWT configuration is missing in Azure App Settings."
    );
}

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)
                )
            };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Homepage
app.MapGet("/", () =>
    Results.Content("""
        <!DOCTYPE html>
        <html>
        <head>
            <title>CampSync API</title>
        </head>
        <body style="font-family:Arial;text-align:center;padding:80px">
            <h1>Welcome to CampSync API!</h1>
            <h3>Backend application is running successfully.</h3>
            <p>API Status: Healthy</p>
            <a href="/health">Check API Health</a>
            <br/><br/>
            <a href="/swagger">Open API Documentation</a>
        </body>
        </html>
        """, "text/html")
).AllowAnonymous();

// Health endpoint
app.MapGet("/health", () =>
    Results.Ok(new
    {
        status = "Healthy",
        application = "CampSync API"
    })
).AllowAnonymous();

// Swagger - enable in production too
app.UseSwagger();

app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
