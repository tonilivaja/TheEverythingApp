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

		// Read the token only from the httpOnly cookie. Without the cookie, NoResult stops the handler; otherwise it
		// would read the token from an Authorization: Bearer header.
		options.Events = new JwtBearerEvents
		{
			OnMessageReceived = ctx =>
			{
				var token = ctx.Request.Cookies["jwt"];
				if (string.IsNullOrEmpty(token))
					ctx.NoResult();
				else
					ctx.Token = token;
				return Task.CompletedTask;
			}
		};
	});

// Infrastructure services (IAuthService, IJwtService, ...)
builder.Services.AddInfrastructure();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// An exception that no controller handles returns 500 with { "message": "..." }, the same shape as the 400 and 409
// messages, so the app can show it. The middleware logs the exception; the response does not contain its details.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
	context.Response.StatusCode = StatusCodes.Status500InternalServerError;
	await context.Response.WriteAsJsonAsync(new { message = ServerErrorMessage });
}));

if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference();
	// Lets Visual Studio and VS Code debug the Blazor app in the browser.
	app.UseWebAssemblyDebugging();
}

app.UseHttpsRedirection();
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

public partial class Program
{
	public const string ServerErrorMessage = "Something went wrong on the server. Try again; if it keeps happening, check the API log.";
}
