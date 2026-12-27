using System;
using System.Collections.Generic;
using BTD_Mod_Helper.Api;
using HarmonyLib;
using MelonLoader;
using UIRestyle.Core;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UIRestyle;

// Shows the mod's picture over the game's. overrideSprite leaves the game's own choice in place,
// so clearing it gives the stock look back.
public static class SpriteSkinner {
	private static readonly Dictionary<string, Sprite> made = new();
	private static readonly HashSet<int> mine = new();
	// what the game had coloured a picture we turned black and gold, and the colour we gave it
	private static readonly Dictionary<int, (Color game, Color ours)> tints = new();
	private static int failures;
	private static bool? enabled;
	// pictures the game may colour again after we have dealt with them
	private static readonly HashSet<IntPtr> watched = new();
	private static bool recolouring;
	// near black, too grey for DarkBox to take it for a tint of the game's
	private static readonly Color Dark = new(0.08f, 0.09f, 0.11f);

	// read once: the setting applies after a restart, so half a screen never changes under the player
	public static bool Enabled => enabled ??= Settings.NewPanels;

	// one picture that goes wrong is left as the game's; the others carry on
	public static void Apply(Image image) {
		try {
			ScreenLog.Picture(image);
			if (!Enabled) { return; }
			// a reused image must not keep the colour of the picture it showed before
			Restore(image);
			if (failures >= 25) { Clear(image); return; }
			Skin(image);
		} catch (Exception e) {
			if (++failures == 1) { MelonLogger.Error("Reskin failed on a picture, leaving it as the game's: " + e); }
			try { Clear(image); } catch (Exception) { /* the picture is gone */ }
		}
	}

	private static void Skin(Image image) {
		// the loading screen spins an upgrade frame; an ornate one tumbling round looks wrong
		if (image.name == "Spinner") { return; }
		Sprite game = image.sprite;
		if (game == null) { Clear(image); return; }
		if (Recolour.IsBox(game.name) || SkinMap.IgnoresTint(game.name)) { watched.Add(image.Pointer); }
		var color = image.color;
		string? skin = SkinMap.For(game.name);
		if (skin != null) {
			var sprite = For(skin, game);
			if (sprite == null) { Clear(image); return; }
			image.overrideSprite = sprite;
			if (SkinMap.IgnoresTint(game.name) && (color.r < 1f || color.g < 1f || color.b < 1f)) {
				Tint(image, new Color(1f, 1f, 1f, color.a));
			}
			return;
		}
		var look = Recolour.LookFor(game.name);
		if (look != Look.None) {
			var copy = Recoloured.For(game, look);
			if (copy != null) {
				mine.Add(copy.GetInstanceID());
				image.overrideSprite = copy;
				return;
			}
		}
		Clear(image);
		bool dark = color.r == Dark.r && color.g == Dark.g && color.b == Dark.b;
		if (!dark && Recolour.DarkBox(game.name, color.r, color.g, color.b)) {
			Tint(image, new Color(Dark.r, Dark.g, Dark.b, color.a));
		}
	}

	private static void Clear(Image image) {
		var current = image.overrideSprite;
		if (current != null && mine.Contains(current.GetInstanceID())) { image.overrideSprite = null; }
	}

	private static void Tint(Image image, Color ours) {
		tints[image.GetInstanceID()] = (image.color, ours);
		Paint(image, ours);
	}

	private static void Restore(Image image) {
		if (!tints.Remove(image.GetInstanceID(), out var tint)) { return; }
		var now = image.color;
		if (now.r == tint.ours.r && now.g == tint.ours.g && now.b == tint.ours.b) {
			Paint(image, new Color(tint.game.r, tint.game.g, tint.game.b, now.a));
		}
	}

	// our own colouring must not look like the game's to the colour hook
	private static void Paint(Image image, Color color) {
		bool before = recolouring;
		recolouring = true;
		try { image.color = color; } finally { recolouring = before; }
	}

	public static void Retinted(Graphic graphic) {
		if (recolouring || !watched.Contains(graphic.Pointer)) { return; }
		var image = graphic.TryCast<Image>();
		if (image == null) { return; }
		// the game has chosen a colour of its own, so the one saved before is out of date
		tints.Remove(image.GetInstanceID());
		Apply(image);
	}

	private static Sprite? For(string skin, Sprite game) {
		// the game has some pictures at more than one size; keep this one's proportions and borders
		var border = game.border;
		string key = $"{skin}|{game.name}";
		if (made.TryGetValue(key, out var cached) && cached != null) { return cached; }
		var texture = ModContent.GetTexture<Mod>(skin);
		if (texture == null) {
			MelonLogger.Warning("Missing picture " + skin);
			return null;
		}
		bool sliced = border != Vector4.zero;
		float scale = sliced ? texture.width / game.rect.width : 1f;
		var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
			game.pixelsPerUnit * scale, 0, SpriteMeshType.FullRect, border * scale);
		sprite.name = "UIRestyle-" + skin;
		Object.DontDestroyOnLoad(sprite);
		made[key] = sprite;
		mine.Add(sprite.GetInstanceID());
		return sprite;
	}
}

[HarmonyPatch]
internal static class ImageHooks {
	[HarmonyPatch(typeof(Image), nameof(Image.OnEnable))]
	[HarmonyPatch(typeof(Image), nameof(Image.sprite), MethodType.Setter)]
	[HarmonyPostfix]
	private static void Postfix(Image __instance) => SpriteSkinner.Apply(__instance);

	[HarmonyPatch(typeof(Graphic), nameof(Graphic.color), MethodType.Setter)]
	[HarmonyPostfix]
	private static void Colour(Graphic __instance) => SpriteSkinner.Retinted(__instance);
}
