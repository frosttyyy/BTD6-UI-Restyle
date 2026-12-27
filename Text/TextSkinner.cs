using System;
using System.Collections.Generic;
using Il2CppNinjaKiwi.Localization;
using Il2CppTMPro;
using UIRestyle.Core;
using UnityEngine;
using UnityEngine.UI;

namespace UIRestyle;

public static class TextSkinner {
	// what the game gave the text: every apply works from these, so applying twice changes nothing
	private record Original(TextStyle Style, float Size, float Min, Vector4 Margin, Material Material, Material Spare, float PointSize);
	private static readonly Dictionary<int, Original> originals = new();
	// what each label looked like when last fitted: the game rewrites some every frame
	private record Fitted(string Text, float Width, float Height, Color Colour, IntPtr Font, IntPtr Material);
	private static readonly Dictionary<int, Fitted> fitted = new();

	public static void Apply(TMP_Text text) {
		int id = text.GetInstanceID();
		TMP_FontAsset font = text.font;
		if (font == null) { return; }
		bool game = font.name.StartsWith("Btd6Font");
		if (!originals.TryGetValue(id, out var original)) {
			if (!game || text.GetComponentInParent<TMP_InputField>() != null) { return; }
			string path = Path(text.transform);
			var style = TextStyles.For(font.name, path);
			if (style == null) { return; }
			bool auto = text.enableAutoSizing;
			float size = auto ? text.fontSizeMax : text.fontSize;
			original = new Original(style, size, auto ? text.fontSizeMin : size, text.margin, text.fontSharedMaterial, font.material, font.faceInfo.pointSize);
		}
		// without usable fonts the game's stay, and the capitals and colours are still fixed
		if (game && Settings.NewFonts && Fonts.Load(font)) { Fonts.AddFallback(font); }
		originals[id] = original;
		fitted.Remove(id);

		if (!NewFonts) {
			Show(text);
			Fit(text);
			return;
		}

		SetFont(text, original, original.Style.Font);
		text.enableAutoSizing = true;
		text.fontSizeMax = original.Size * original.Style.SizeScale;
		text.fontSizeMin = Mathf.Min(original.Min, original.Size * original.Style.MinScale);
		var margin = original.Margin;
		var style2 = original.Style;
		text.margin = new Vector4(margin.x + style2.OffsetX, margin.y - style2.OffsetY, margin.z - style2.OffsetX, margin.w + style2.OffsetY);
		Show(text);
		Fit(text);
	}

	private static bool NewFonts => Settings.NewFonts && Fonts.Ready;

	private static void Show(TMP_Text text) {
		string current = text.text;
		string recased = Recase(text, current);
		if (recased != current) { text.text = recased; }
	}

	// for a text already restyled: the string it is about to show, in the right capitals
	public static string Recase(TMP_Text text, string value) {
		if (!Settings.FixCapitals || value == null || !originals.TryGetValue(text.GetInstanceID(), out var original)) { return value!; }
		var manager = LocalizationManager.Instance;
		if (manager == null || manager.ActiveLanguage != Language.English) { return value; }
		return Casing.Apply(value, original.Style.Case);
	}

	// narrow font where the normal one would have to shrink too far
	public static void Fit(TMP_Text text) {
		if (!originals.TryGetValue(text.GetInstanceID(), out var original)) { return; }
		int id = text.GetInstanceID();
		if (fitted.TryGetValue(id, out var last) && last == State(text)) { return; }
		// before the size checks: rows can report no width of their own and still be drawn
		Lighten(text);
		if (!NewFonts) { return; }
		var rect = text.rectTransform.rect;
		// before layout there is no room to measure against
		if (rect.width < 1f || rect.height < 1f || !text.isActiveAndEnabled) { return; }
		SetFont(text, original, original.Style.Font);
		text.ForceMeshUpdate();
		if (TextStyles.NeedsCondensed(text.fontSize, original.Size)) {
			SetFont(text, original, FontRole.Condensed);
			text.ForceMeshUpdate();
		}
		ScreenLog.Text(text, Game(original).name);
		fitted[id] = State(text);
	}

	private static Fitted State(TMP_Text text) {
		var rect = text.rectTransform.rect;
		var font = text.font;
		var material = text.fontSharedMaterial;
		return new Fitted(text.text, rect.width, rect.height, text.color,
			font == null ? IntPtr.Zero : font.Pointer, material == null ? IntPtr.Zero : material.Pointer);
	}

	// the game gave a label a material of its own; take its colours and put the atlas back
	public static void Rematerial(TMP_Text text) {
		int id = text.GetInstanceID();
		if (!originals.TryGetValue(id, out var original)) { return; }
		var material = text.fontSharedMaterial;
		if (!NewFonts) { return; }
		if (material != null) { originals[id] = original with { Material = material }; }
		Fit(text);
		if (text.rectTransform.rect.width < 1f) { SetFont(text, originals[id], original.Style.Font); }
	}

	// the game writes some popups in black, which the dark panels swallow
	private static void Lighten(TMP_Text text) {
		var color = text.color;
		if (color.grayscale >= 0.4f || !OnDarkPanel(text.transform)) { return; }
		text.color = new Color(0.9f, 0.92f, 0.95f, color.a);
	}

	// the nearest ancestor with a picture decides, so black text on a button or a light chip stays
	private static bool OnDarkPanel(Transform transform) {
		for (var parent = transform.parent; parent != null; parent = parent.parent) {
			var image = parent.GetComponent<Image>();
			if (image == null || image.sprite == null || image.color.a < 0.5f) { continue; }
			// a hollow frame shows whatever is behind it
			if (image.sprite.name.Contains("Frame")) { continue; }
			return SpriteSkinner.Enabled && SkinMap.IsDarkPanel(image.sprite.name);
		}
		return false;
	}

	// font and material are both needed, or labels garble
	private static void SetFont(TMP_Text text, Original original, FontRole role) {
		var asset = Fonts.Asset(role);
		var material = Fonts.Material(role, original.Style.Outline, Game(original), original.PointSize);
		if (text.font.Pointer != asset.Pointer) { text.font = asset; }
		if (text.fontSharedMaterial == null || text.fontSharedMaterial.Pointer != material.Pointer) { text.fontSharedMaterial = material; }
	}

	// the label's own material can be destroyed with its screen; the font's lasts
	private static Material Game(Original original) => original.Material != null ? original.Material : original.Spare;

	public static string Path(Transform transform) {
		string path = transform.name;
		for (var parent = transform.parent; parent != null; parent = parent.parent) { path = parent.name + "/" + path; }
		return path;
	}
}
