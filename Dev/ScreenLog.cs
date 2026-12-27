using System.Collections.Generic;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine.UI;

namespace UIRestyle;

// With LogScreens on, says once what each screen is made of, so a picture of a problem
// can be matched to the object behind it.
internal static class ScreenLog {
	private static readonly HashSet<string> seen = new();

	public static void Text(TMP_Text text, string gameFont) {
		if (!Settings.LogScreens) { return; }
		string path = TextSkinner.Path(text.transform);
		Once($"TEXT {path} font={gameFont}");
		var rect = text.rectTransform.rect;
		var drawn = text.textBounds.size;
		if (drawn.x > rect.width + 1f || drawn.y > rect.height + 1f) {
			Once($"OVERFLOW {path} needs {drawn.x:F0}x{drawn.y:F0} has {rect.width:F0}x{rect.height:F0}");
		}
	}

	public static void Picture(Image image) {
		if (!Settings.LogScreens) { return; }
		var sprite = image.sprite;
		if (sprite == null) { return; }
		string name = sprite.name;
		var color = image.color;
		Once($"SPRITE {name} {sprite.rect.width}x{sprite.rect.height} border={sprite.border.x},{sprite.border.y},{sprite.border.z},{sprite.border.w} color={color.r:F2},{color.g:F2},{color.b:F2},{color.a:F2} at {TextSkinner.Path(image.transform)}");
	}

	private static void Once(string line) {
		if (seen.Add(line)) { MelonLogger.Msg(line); }
	}
}
