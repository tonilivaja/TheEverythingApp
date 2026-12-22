using MudBlazor;

namespace TheEverythingApp.Web.Common;

public static class DialogDefaults
{
	public static DialogOptions Options => new() { MaxWidth = MaxWidth.Small, FullWidth = true, CloseOnEscapeKey = true };
}
