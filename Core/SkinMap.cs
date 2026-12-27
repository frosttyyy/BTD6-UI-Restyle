using System.Collections.Generic;

namespace UIRestyle.Core;

// Only these game pictures are swapped, by exact name, so other mods' art is left alone.
public static class SkinMap {
	private static readonly Dictionary<string, string> Skins = new() {
		["SmallPanelWhite"] = "UiPanel",
		["BrownPanelSmall"] = "UiPanel",
		["BluePanelSmall"] = "UiPanel",
		["EditorTabBlue"] = "UiPanel",
		// large panels, drawn with tighter corners to fit their narrow stretching borders
		["MainBgPanel"] = "UiPanelBig",
		["MainBgPanelJukebox"] = "UiPanelBig",
		["MainBGPanelBlue"] = "UiPanelBig",
		["MainPanelStoreBlue"] = "UiPanelBig",
		["MainPanelStorePurple"] = "UiPanelBig",
		["TrophyBGPanelBlue"] = "UiPanelBig",
		["MapPanel"] = "UiPanelBig",
		// a finished map's medal frame: the game's black border is "Hematite", gold is UiSelected below
		["MainBGPanelBronze"] = "UiMapBronze",
		["MainBGPanelSilver"] = "UiMapSilver",
		["MainBgPanelHematite"] = "UiMapBlack",
		// the places worth a closer look get finer work
		["InfoContainer"] = "UiOrnate",
		["InfoContainerParagon"] = "UiOrnate",
		["MainBgPanelParagon"] = "UiOrnate",
		["BossPanel"] = "UiBossPanel",
		["BossFrame"] = "UiBossFrame",
		["UpgradeContainerParagon"] = "UiUpgradeParagon",
		["UpgradeContainerSkillParagon"] = "UiUpgradeSkill",
		["UpgradeContainerTier5"] = "UiUpgradeTier5",
		["UpgradeContainerGrey"] = "UiUpgradeGrey",
		["TowerContainerParagonLarge"] = "UiCardParagon",
		["ParagonBtnLong"] = "UiBtnParagon",
		["BlueInsertPanel"] = "UiInset",
		["BlueInsertPanelRound"] = "UiInset",
		["BrownInsertPanel"] = "UiInset",
		["BrownInsertPanelLight"] = "UiInset",
		["BrownInsertPanelDark"] = "UiInset",
		["InsertPanelWhite"] = "UiInset",
		["MainPanelStoreBlueIn"] = "UiInset",
		["MainBGPanelGold"] = "UiSelected",
		["MainBGPanelYellow"] = "UiSelected",
		["StatsTabYellow"] = "UiSelected",
		["TitleContainer"] = "UiHeading",
		["RedRibbonShop"] = "UiHeading",
		["BossRibbon"] = "UiHeading",
		["BlueBtnSquare"] = "UiBtnSquare",
		["SmallSquareDarkInner"] = "UiPanel",
		["StatsTabBlue"] = "UiPanel",
		["MainBGPanelBlueNotches"] = "UiPanelMain",
		["SmallFrameThin"] = "UiFrameThin",
		["TitleBannerCommonWhite"] = "UiBanner",
		["GreenBtnLongTitle"] = "UiBtnGo",
		["GreenBtnLong"] = "UiBtnGo",
		["RedBtnLong"] = "UiBtnStop",
		["YellowBtnLong"] = "UiBtnWarn",
		["TowerContainerPrimary"] = "UiCardPrimary",
		["TowerContainerPrimaryLarge"] = "UiCardPrimary",
		["TowerContainerMilitary"] = "UiCardMilitary",
		["TowerContainerMilitaryLarge"] = "UiCardMilitary",
		["TowerContainerMagic"] = "UiCardMagic",
		["TowerContainerMagicLarge"] = "UiCardMagic",
		["TowerContainerSupport"] = "UiCardSupport",
		["TowerContainerSupportLarge"] = "UiCardSupport"
	};

	// pictures whose skin is dark where the game's was light enough to carry black text
	public static bool IsDarkPanel(string spriteName) => IgnoresTint(spriteName) || (For(spriteName)?.StartsWith("UiCard") ?? false);

	// panels stay black and gold whatever colour the game asks for; buttons and cards keep theirs,
	// which is how the game greys them out
	public static bool IgnoresTint(string spriteName) =>
		For(spriteName) is "UiPanel" or "UiPanelBig" or "UiPanelMain" or "UiInset" or "UiSelected" or "UiFrameThin" or "UiBanner" or "UiHeading"
			or "UiOrnate" or "UiBossPanel" or "UiBossFrame"
			or "UiMapBronze" or "UiMapSilver" or "UiMapBlack";

	// Mod Helper shows copies of the game's pictures, named with "(Clone)"
	public static string? For(string gameSpriteName) => Skins.TryGetValue(gameSpriteName.Replace("(Clone)", ""), out var skin) ? skin : null;
}
