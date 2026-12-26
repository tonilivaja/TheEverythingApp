using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using TheEverythingApp.Web;
using TheEverythingApp.Web.Features.Auth;
using TheEverythingApp.Web.Features.Birthdays;
using TheEverythingApp.Web.Features.Body;
using TheEverythingApp.Web.Features.Habits;
using TheEverythingApp.Web.Features.Settings;
using TheEverythingApp.Web.Features.Todos;
using TheEverythingApp.Web.Features.Workouts;

// The same formats on every device, whatever the browser language: English texts, the Croatian date
// format (22.12.2026.), Monday as the first day of the week, and numbers as 2,300.5.
var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
culture.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy.";
culture.DateTimeFormat.FirstDayOfWeek = DayOfWeek.Monday;
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
CultureInfo.CurrentCulture = culture;
CultureInfo.CurrentUICulture = culture;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API is served from the same origin as the app, so relative URLs such as "api/habits" work
// and the browser sends the jwt cookie with every request.
builder.Services.AddScoped(sp => new HttpClient(new SessionExpiredHandler(sp) { InnerHandler = new HttpClientHandler() })
{
	BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<CookieAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CookieAuthenticationStateProvider>());

builder.Services.AddScoped<HabitsClient>();
builder.Services.AddScoped<SettingsClient>();
builder.Services.AddScoped<TodosClient>();
builder.Services.AddScoped<WorkoutsClient>();
builder.Services.AddScoped<BodyClient>();
builder.Services.AddScoped<BirthdaysClient>();

builder.Services.AddMudServices();

await builder.Build().RunAsync();
