using MudBlazor;

namespace TheEverythingApp.Web.Layout;

// The app's MudBlazor theme. Light and dark follow the device setting (MainLayout).
// Neutral grays (the Tailwind "zinc" scale), a near-black primary color (white in dark mode),
// and green and red only for status. Blue (Info) marks today.
// The page background and the colors used before Blazor starts are repeated in wwwroot/css/app.css,
// and the theme colors in index.html and manifest.webmanifest (theme-color).
public static class AppTheme
{
	// The device's own UI font: San Francisco on iPhone and Mac, Segoe UI on Windows.
	private static readonly string[] FontFamily =
		["-apple-system", "BlinkMacSystemFont", "Segoe UI Variable Text", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

	public static MudTheme Theme { get; } = new()
	{
		PaletteLight = new PaletteLight
		{
			Primary = "#18181B",
			PrimaryContrastText = "#FFFFFF",
			Secondary = "#71717A",
			Success = "#16A34A",
			Error = "#DC2626",
			Warning = "#D97706",
			Info = "#2563EB",
			Background = "#FFFFFF",
			BackgroundGray = "#F4F4F5",
			Surface = "#FFFFFF",
			AppbarBackground = "#FFFFFF",
			AppbarText = "#09090B",
			DrawerBackground = "#FAFAFA",
			DrawerText = "#3F3F46",
			DrawerIcon = "#71717A",
			TextPrimary = "#09090B",
			TextSecondary = "#71717A",
			TextDisabled = "#A1A1AA",
			LinesDefault = "#E4E4E7",
			LinesInputs = "#D4D4D8",
			TableLines = "#E4E4E7",
			TableHover = "#F4F4F5",
			Divider = "#E4E4E7",
			ActionDefault = "#52525B"
		},
		PaletteDark = new PaletteDark
		{
			Primary = "#FAFAFA",
			PrimaryContrastText = "#18181B",
			Secondary = "#A1A1AA",
			Success = "#22C55E",
			Error = "#EF4444",
			Warning = "#F59E0B",
			Info = "#60A5FA",
			Background = "#09090B",
			BackgroundGray = "#18181B",
			Surface = "#111113",
			AppbarBackground = "#09090B",
			AppbarText = "#FAFAFA",
			DrawerBackground = "#0C0C0E",
			DrawerText = "#D4D4D8",
			DrawerIcon = "#A1A1AA",
			TextPrimary = "#FAFAFA",
			TextSecondary = "#A1A1AA",
			TextDisabled = "#52525B",
			LinesDefault = "#27272A",
			LinesInputs = "#3F3F46",
			TableLines = "#27272A",
			TableHover = "#18181B",
			Divider = "#27272A",
			ActionDefault = "#A1A1AA"
		},
		LayoutProperties = new LayoutProperties
		{
			DefaultBorderRadius = "6px",
			AppbarHeight = "56px",
			DrawerWidthLeft = "248px"
		},
		Typography = new Typography
		{
			Default = new DefaultTypography { FontFamily = FontFamily, FontSize = "0.875rem" },
			H4 = new H4Typography { FontFamily = FontFamily, FontSize = "1.5rem", FontWeight = "700", LineHeight = "1.25", LetterSpacing = "-0.02em" },
			H5 = new H5Typography { FontFamily = FontFamily, FontSize = "1.25rem", FontWeight = "600", LineHeight = "1.3", LetterSpacing = "-0.015em" },
			H6 = new H6Typography { FontFamily = FontFamily, FontSize = "0.9375rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "-0.005em" },
			Subtitle1 = new Subtitle1Typography { FontFamily = FontFamily, FontSize = "0.875rem", FontWeight = "500" },
			Subtitle2 = new Subtitle2Typography { FontFamily = FontFamily, FontSize = "0.8125rem", FontWeight = "600" },
			Body1 = new Body1Typography { FontFamily = FontFamily, FontSize = "0.875rem", LineHeight = "1.5" },
			Body2 = new Body2Typography { FontFamily = FontFamily, FontSize = "0.8125rem", LineHeight = "1.5" },
			Button = new ButtonTypography { FontFamily = FontFamily, FontSize = "0.8125rem", FontWeight = "500", TextTransform = "none", LetterSpacing = "0" },
			Caption = new CaptionTypography { FontFamily = FontFamily, FontSize = "0.75rem" },
			Overline = new OverlineTypography { FontFamily = FontFamily }
		}
	};
}
