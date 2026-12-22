using MudBlazor;

namespace TheEverythingApp.Web.Layout;

// The app's MudBlazor theme. Light and dark follow the device setting (MainLayout).
// The page background and the colors used before Blazor starts are repeated in wwwroot/css/app.css,
// and the accent color in index.html and manifest.webmanifest (theme-color).
public static class AppTheme
{
	// The device's own UI font: San Francisco on iPhone and Mac, Segoe UI on Windows.
	private static readonly string[] FontFamily =
		["-apple-system", "BlinkMacSystemFont", "Segoe UI Variable Text", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

	public static MudTheme Theme { get; } = new()
	{
		PaletteLight = new PaletteLight
		{
			Primary = "#4F46E5",
			Secondary = "#64748B",
			Success = "#16A34A",
			Error = "#DC2626",
			Warning = "#D97706",
			Info = "#0284C7",
			Background = "#F5F6F8",
			BackgroundGray = "#EEF0F3",
			Surface = "#FFFFFF",
			AppbarBackground = "#FFFFFF",
			AppbarText = "#1F2937",
			DrawerBackground = "#FFFFFF",
			DrawerText = "#374151",
			DrawerIcon = "#6B7280",
			TextPrimary = "#1F2937",
			TextSecondary = "#6B7280",
			TextDisabled = "#A3A9B3",
			LinesDefault = "#E4E7EC",
			LinesInputs = "#CDD2DA",
			TableLines = "#E4E7EC",
			Divider = "#E4E7EC",
			ActionDefault = "#6B7280"
		},
		PaletteDark = new PaletteDark
		{
			Primary = "#818CF8",
			Secondary = "#94A3B8",
			Success = "#22C55E",
			Error = "#F87171",
			Warning = "#FBBF24",
			Info = "#38BDF8",
			Background = "#0F1115",
			BackgroundGray = "#1E222A",
			Surface = "#171A20",
			AppbarBackground = "#171A20",
			AppbarText = "#E6E8EB",
			DrawerBackground = "#171A20",
			DrawerText = "#D1D5DB",
			DrawerIcon = "#9CA3AF",
			TextPrimary = "#E6E8EB",
			TextSecondary = "#9CA3AF",
			TextDisabled = "#5B6270",
			LinesDefault = "#2A2F37",
			LinesInputs = "#3A404A",
			TableLines = "#2A2F37",
			Divider = "#2A2F37",
			ActionDefault = "#9CA3AF"
		},
		LayoutProperties = new LayoutProperties
		{
			DefaultBorderRadius = "8px",
			AppbarHeight = "60px"
		},
		Typography = new Typography
		{
			Default = new DefaultTypography { FontFamily = FontFamily },
			H4 = new H4Typography { FontFamily = FontFamily, FontSize = "1.5rem", FontWeight = "600", LineHeight = "1.3", LetterSpacing = "-0.01em" },
			H5 = new H5Typography { FontFamily = FontFamily, FontSize = "1.25rem", FontWeight = "600", LineHeight = "1.35", LetterSpacing = "-0.005em" },
			H6 = new H6Typography { FontFamily = FontFamily, FontSize = "1rem", FontWeight = "600", LineHeight = "1.4" },
			Subtitle1 = new Subtitle1Typography { FontFamily = FontFamily, FontWeight = "500" },
			Subtitle2 = new Subtitle2Typography { FontFamily = FontFamily, FontWeight = "600" },
			Body1 = new Body1Typography { FontFamily = FontFamily, FontSize = "0.9375rem" },
			Body2 = new Body2Typography { FontFamily = FontFamily },
			Button = new ButtonTypography { FontFamily = FontFamily, FontWeight = "600", TextTransform = "none", LetterSpacing = "0" },
			Caption = new CaptionTypography { FontFamily = FontFamily },
			Overline = new OverlineTypography { FontFamily = FontFamily }
		}
	};
}
