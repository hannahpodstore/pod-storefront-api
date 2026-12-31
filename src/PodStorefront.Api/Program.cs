using System.Text;
using Ganss.Xss;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PodStorefront.Api.Auth;
using PodStorefront.Api.Catalog;
using PodStorefront.Api.Data;
using PodStorefront.Api.Endpoints;
using PodStorefront.Api.Printify;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<HtmlSanitizer>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("StorefrontUi", policy => policy
        .WithOrigins("http://localhost:4200", "https://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod());
});
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
builder.Services.AddOptions<PrintifyOptions>()
    .BindConfiguration(PrintifyOptions.SectionName);
builder.Services.AddOptions<AdminAuthOptions>()
    .BindConfiguration(AdminAuthOptions.SectionName);
builder.Services.AddOptions<PrintifyWebhookOptions>()
    .BindConfiguration(PrintifyWebhookOptions.SectionName);
builder.Services.AddSingleton<PrintifyWebhookSignatureValidator>();
builder.Services.AddHttpClient<IPrintifyCatalogClient, PrintifyCatalogClient>(client =>
{
    client.BaseAddress = new Uri("https://api.printify.com/v1/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("HannahStoreApp/1.0");
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<AdminProductService>();
builder.Services.AddScoped<PrintifySyncService>();
builder.Services.AddSingleton<AdminTokenService>();

var adminAuth = builder.Configuration
    .GetSection(AdminAuthOptions.SectionName)
    .Get<AdminAuthOptions>() ?? new AdminAuthOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = adminAuth.Issuer,
            ValidateAudience = true,
            ValidAudience = adminAuth.Audience,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(adminAuth.SigningKey),
            IssuerSigningKey = string.IsNullOrWhiteSpace(adminAuth.SigningKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(adminAuth.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Admin"));
});

var app = builder.Build();

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "PodStorefront API v1");
    });
}

app.UseCors("StorefrontUi");
app.UseAuthentication();
app.UseAuthorization();
app.MapProductEndpoints();
app.MapAdminEndpoints();
app.MapPrintifyWebhookEndpoints();
app.MapWorkoutEndpoints();

app.Run();

public partial class Program;
