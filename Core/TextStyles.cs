using System;
using System.Collections.Generic;
using System.Linq;

namespace UIRestyle.Core;

public enum FontRole { Title, Body, Condensed }
public enum Outline { None, Thin, Strong }

// sizes are multiples of the game's size, offsets are in the text's own units (right and up)
public record TextStyle(FontRole Font, float SizeScale, float MinScale, float OffsetX, float OffsetY, Outline Outline, CaseMode Case);

public static class TextStyles {
	private static readonly TextStyle Title = new(FontRole.Title, 1f, 0.6f, 0f, 0f, Outline.Strong, CaseMode.Title);
	private static readonly TextStyle Body = new(FontRole.Body, 1f, 0.6f, 0f, 0f, Outline.Thin, CaseMode.Sentence);

	// text whose own name holds one of these is what a player typed or was given: never recased
	private static readonly string[] Keep = { "PlayerName", "Code", "UserId", "Username", "PlayerId", "NamedMonkeyPanel", "TowerNameText", "PlayerInfo/Name" };

	// places that need their own size or position, matched on the end of the object path
	private static readonly List<(string suffix, Func<TextStyle, TextStyle> change)> Places = new() {
		// the card's tower experience: a heavy outline at that size drowns the green on black
		("XpAmount", style => style with { Outline = Outline.None }),
		// these sit side by side or in rows with less room than the new fonts want
		("SupportTools/Text", style => style with { SizeScale = 0.82f }),
		("NexusButton/Text", style => style with { SizeScale = 0.82f }),
		("UpgradeButton/UpgradeName", style => style with { SizeScale = 0.85f })
	};

	public static TextStyle? For(string gameFont, string path) {
		TextStyle? style = gameFont switch {
			"Btd6FontTitleSDF" => Title,
			"Btd6FontBodySDF" => Body,
			_ => null // another mod's own font
		};
		if (style == null) { return null; }
		if (Keep.Any(path.Contains)) { style = style with { Case = CaseMode.Untouched }; }
		foreach (var (suffix, change) in Places) {
			if (path.EndsWith(suffix, StringComparison.Ordinal)) { style = change(style); }
		}
		return style;
	}

	// the one line logged when a font cannot be used; null when all can
	public static string? BrokenFonts(IReadOnlyList<string> files) =>
		files.Count == 0 ? null : $"Could not use {string.Join(", ", files)}; keeping the game's fonts";

	// shrinking further than this to fit looks worse than a narrower font
	public static bool NeedsCondensed(float fittedSize, float originalSize) => fittedSize < originalSize * 0.75f;
}
