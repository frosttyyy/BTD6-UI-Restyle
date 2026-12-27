using System;
using System.Collections.Generic;
using System.IO;
using Il2CppTMPro;
using MelonLoader;
using MelonLoader.Utils;
using UIRestyle.Core;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace UIRestyle;

// The mod's three fonts, made from the TTF files inside the DLL.
public static class Fonts {
	private static readonly Dictionary<FontRole, string> Files = new() {
		[FontRole.Title] = "SpaceGrotesk-Bold.ttf",
		[FontRole.Body] = "PlusJakartaSans-Medium.ttf",
		[FontRole.Condensed] = "BarlowCondensed-SemiBold.ttf"
	};
	private static readonly Dictionary<FontRole, TMP_FontAsset> assets = new();
	private static readonly Dictionary<string, Material> materials = new();
	private static bool tried;

	public static bool Ready { get; private set; }

	// Makes the fonts the first time only. False means the game's own fonts stay.
	public static bool Load(TMP_FontAsset gameFont) {
		if (tried) { return Ready; }
		tried = true;
		var broken = new List<string>();
		try {
			string folder = Path.Combine(MelonEnvironment.UserDataDirectory, "UIRestyle");
			Directory.CreateDirectory(folder);
			foreach (var (role, file) in Files) {
				TMP_FontAsset? asset = null;
				try { asset = Make(Extract(folder, file)); } catch (Exception) { /* reported below, with the others */ }
				if (asset != null) { assets[role] = asset; } else { broken.Add(file); }
			}
			foreach (var asset in assets.Values) { AddFallback(asset, gameFont); }
			string? line = TextStyles.BrokenFonts(broken);
			Ready = line == null;
			if (line == null) { MelonLogger.Msg("Fonts ready"); } else { MelonLogger.Warning(line); }
		} catch (Exception e) {
			MelonLogger.Error("Fonts failed to load, keeping the game's: " + e.Message);
		}
		return Ready;
	}

	// characters the new fonts lack (other languages) are drawn with the game's
	public static void AddFallback(TMP_FontAsset gameFont) {
		foreach (var asset in assets.Values) { AddFallback(asset, gameFont); }
	}

	public static TMP_FontAsset Asset(FontRole role) => assets[role];

	private static readonly string[] Colours = { "_FaceColor", "_OutlineColor", "_UnderlayColor" };
	private static readonly string[] Numbers = {
		"_FaceDilate", "_OutlineWidth", "_OutlineSoftness",
		"_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlayDilate", "_UnderlaySoftness"
	};
	// thicknesses are fractions of the atlas padding, which differs between the game's fonts and these

	// The game colours each label with its own material (green, blue, plain...), so the new font
	// takes those colours rather than one look for everything.
	public static Material Material(FontRole role, Outline outline, Material game, float gamePointSize) {
		var own = assets[role];
		float scale = game.GetFloat("_GradientScale") / gamePointSize
			/ (own.material.GetFloat("_GradientScale") / own.faceInfo.pointSize);
		string key = role + "|" + outline + "|" + scale;
		if (outline != Outline.None) {
			key += "|" + game.IsKeywordEnabled("OUTLINE_ON") + game.IsKeywordEnabled("UNDERLAY_ON");
			foreach (var name in Colours) { key += "|" + game.GetColor(name); }
			foreach (var name in Numbers) { key += "|" + game.GetFloat(name); }
		}
		if (materials.TryGetValue(key, out var cached) && cached != null) { return cached; }

		var material = new Material(assets[role].material);
		if (outline != Outline.None) {
			foreach (var name in Colours) { material.SetColor(name, game.GetColor(name)); }
			foreach (var name in Numbers) { material.SetFloat(name, game.GetFloat(name) * scale); }
			if (game.GetFloat("_OutlineWidth") > 0f) { material.EnableKeyword("OUTLINE_ON"); }
			if (game.IsKeywordEnabled("UNDERLAY_ON")) { material.EnableKeyword("UNDERLAY_ON"); }
		}
		Object.DontDestroyOnLoad(material);
		materials[key] = material;
		return material;
	}

	private static string Extract(string folder, string file) {
		using var source = typeof(Fonts).Assembly.GetManifestResourceStream("UIRestyle.Resources.Fonts." + file)
			?? throw new FileNotFoundException(file + " is not in the mod");
		string path = Path.Combine(folder, file);
		using var target = File.Create(path);
		source.CopyTo(target);
		return path;
	}

	private static TMP_FontAsset? Make(string path) {
		var asset = TMP_FontAsset.CreateFontAsset(path, 0, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
		// a broken file can still give an object, so check that it can draw
		if (asset == null || !asset.TryAddCharacters("Aa0.")) { return null; }
		Object.DontDestroyOnLoad(asset);
		return asset;
	}

	private static void AddFallback(TMP_FontAsset asset, TMP_FontAsset gameFont) {
		asset.fallbackFontAssetTable ??= new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
		if (!asset.fallbackFontAssetTable.Contains(gameFont)) { asset.fallbackFontAssetTable.Add(gameFont); }
	}
}
