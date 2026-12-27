using BTD_Mod_Helper.Api.Data;
using BTD_Mod_Helper.Api.ModOptions;

namespace UIRestyle;

public class Settings : ModSettings {
	public static readonly ModSettingBool NewFonts = new(true) { description = "The mod's own fonts. Applies after a restart." };
	public static readonly ModSettingBool FixCapitals = new(true) { description = "Normal capital letters in English. Applies after a restart." };
	public static readonly ModSettingBool NewPanels = new(true) { description = "Black and gold panels, buttons and cards. Applies after a restart." };
	public static readonly ModSettingBool LogScreens = new(false) { description = "For reporting problems: writes what each screen is made of to the log." };
}
