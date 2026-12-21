using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Infrastructure;
using TheEverythingApp.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// DB context
builder.Services.AddDbContext<AppDbContext>(options =>
	options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// JWT settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// Authentication — reads JWT from httpOnly cookie named "jwt"
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			ValidIssuer = jwtSettings.Issuer,
			ValidAudience = jwtSettings.Audience,
			IssuerSigningKey = new SymmetricSecurityKey(
				Encoding.UTF8.GetBytes(jwtSettings.Secret))
		};

		// Read token from httpOnly cookie instead of Authorization header
		options.Events = new JwtBearerEvents
		{
			OnMessageReceived = ctx =>
			{
				ctx.Token = ctx.Request.Cookies["jwt"];
				return Task.CompletedTask;
			}
		};
	});

// CORS — allow frontend dev server with credentials
builder.Services.AddCors(options =>
{
	options.AddPolicy("Frontend", policy =>
	{
		policy
			.WithOrigins(builder.Configuration["Cors:AllowedOrigin"] ?? "http://localhost:5173")
			.AllowAnyHeader()
			.AllowAnyMethod()
			.AllowCredentials(); // required for cookies
	});
});

// Infrastructure services (IAuthService, IJwtService, ...)
builder.Services.AddInfrastructure();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference();
	// Lets Visual Studio and VS Code debug the Blazor app in the browser.
	app.UseWebAssemblyDebugging();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

// Serves the Blazor WebAssembly app (TheEverythingApp.Web), including _framework/, from the same origin as the API.
app.MapStaticAssets();
app.MapControllers();

// An unknown /api/... path returns 404. Without this, the fallback below would return index.html for it.
app.MapFallback("/api/{**path}", () => Results.NotFound());
// Any other path that is not a file is a client-side route, so the app handles it.
app.MapFallbackToFile("index.html");

app.Run();
