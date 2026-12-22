using TheEverythingApp.Contracts.Features.Workouts;

namespace TheEverythingApp.Web.Features.Workouts;

public static class WorkoutText
{
	public static string Muscle(MuscleGroup muscle) => muscle switch
	{
		MuscleGroup.UpperBack => "Upper back",
		MuscleGroup.LowerBack => "Lower back",
		_ => muscle.ToString()
	};

	public static string Muscles(IEnumerable<MuscleGroup> muscles) => string.Join(", ", muscles.Select(Muscle));

	public static string Kind(WorkoutKind kind) => kind.ToString();

	// For example "45 min" or "1 h 30 min"; empty without a duration.
	public static string Duration(int? minutes) => minutes switch
	{
		null or 0 => "",
		< 60 => $"{minutes} min",
		_ when minutes % 60 == 0 => $"{minutes / 60} h",
		_ => $"{minutes / 60} h {minutes % 60} min"
	};

	public static string Count(int count) => $"{count} {(count == 1 ? "workout" : "workouts")}";
}
