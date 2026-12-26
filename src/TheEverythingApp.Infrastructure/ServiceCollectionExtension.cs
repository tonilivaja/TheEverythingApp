using Microsoft.Extensions.DependencyInjection;
using TheEverythingApp.Application.Features.Auth;
using TheEverythingApp.Application.Features.Birthdays;
using TheEverythingApp.Application.Features.Data;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Application.Features.Todos;
using TheEverythingApp.Application.Features.Body;
using TheEverythingApp.Application.Features.Workouts;
using TheEverythingApp.Infrastructure.Features.Auth;
using TheEverythingApp.Infrastructure.Features.Birthdays;
using TheEverythingApp.Infrastructure.Features.Data;
using TheEverythingApp.Infrastructure.Features.Habits;
using TheEverythingApp.Infrastructure.Features.Todos;
using TheEverythingApp.Infrastructure.Features.Body;
using TheEverythingApp.Infrastructure.Features.Workouts;

namespace TheEverythingApp.Infrastructure;

public static class ServiceCollectionExtension
{
	public static IServiceCollection AddInfrastructure(this IServiceCollection services)
	{
		services.AddScoped<IAuthService, AuthService>();
		services.AddScoped<IJwtService, JwtService>();
		services.AddScoped<IHabitService, HabitService>();
		services.AddScoped<IDataService, DataService>();
		services.AddScoped<ITodoService, TodoService>();
		services.AddScoped<IWorkoutService, WorkoutService>();
		services.AddScoped<IBodyService, BodyService>();
		services.AddScoped<IBirthdayService, BirthdayService>();

		return services;
	}
}
