namespace TheEverythingApp.Application.Common;

// Thrown by a service when a request breaks a rule of the app, for example a duplicate name or a second entry on
// the same date. The message is shown to the user. Controllers catch this exception, and only this one, and return
// 400 or 409 with { message }; every other exception goes to the exception handler in Program.cs and becomes 500.
public class RuleViolationException : Exception
{
	public RuleViolationException(string message) : base(message)
	{
	}
}
