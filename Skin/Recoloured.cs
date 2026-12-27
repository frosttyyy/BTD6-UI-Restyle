using System;
using System.Collections.Generic;
using System.IO;
using MelonLoader;
using MelonLoader.Utils;
using UIRestyle.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UIRestyle;

// Black and gold copies of the game's own pictures, made the first time each is shown.
internal static class Recoloured {
	// by instance id and what it looks like: a freed picture's address is given to the next one
	private static readonly Dictionary<(int, string, int, int), Sprite?> made = new();

	// null leaves the game's picture: one that cannot be read is reported once
	public static Sprite? For(Sprite game, Look look) {
		var key = (game.GetInstanceID(), game.name, (int)game.rect.width, (int)game.rect.height);
		if (made.TryGetValue(key, out var cached) && (cached == null || cached.WasCollected == false)) { return cached; }
		try {
			return made[key] = Make(game, look);
		} catch (Exception e) {
			MelonLogger.Warning($"Could not recolour {game.name}: {e.Message}");
			return made[key] = null;
		}
	}

	private static Sprite? Make(Sprite game, Look look) {
		var rect = game.rect;
		var part = game.textureRect;
		var offset = game.textureRectOffset;
		int width = (int)rect.width, height = (int)rect.height;

		// the game's textures cannot be read directly, so draw one and read that back
		var texture = game.texture;
		var screen = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
		var before = RenderTexture.active;
		var copy = new Texture2D(width, height, TextureFormat.RGBA32, false);
		try {
			Graphics.Blit(texture, screen);
			RenderTexture.active = screen;
			copy.SetPixels32(new Color32[width * height]);
			copy.ReadPixels(part, (int)offset.x, (int)offset.y);
		} finally {
			RenderTexture.active = before;
			RenderTexture.ReleaseTemporary(screen);
		}

		var pixels = copy.GetPixels32();
		var bytes = new byte[width * height * 4];
		for (int i = 0; i < width * height; i++) {
			var c = pixels[i];
			(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2], bytes[i * 4 + 3]) = (c.r, c.g, c.b, c.a);
		}
		Save(copy, game.name + "-before");
		if (look == Look.Ring) {
			// no cut-out yet: the game's picture stays
			if (!Medallions.TryApply(game.name, bytes, width, height, Medallions.Embedded)) {
				Object.Destroy(copy);
				return null;
			}
		} else {
			Recolour.Apply(look, bytes, width, height);
		}
		for (int i = 0; i < width * height; i++) {
			pixels[i] = new Color32(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2], bytes[i * 4 + 3]);
		}
		copy.SetPixels32(pixels);
		copy.wrapMode = TextureWrapMode.Clamp;
		Save(copy, game.name + "-after");
		// the pixels live on the graphics card only from here
		copy.Apply(false, true);

		var sprite = Sprite.Create(copy, new Rect(0, 0, width, height), new Vector2(game.pivot.x / width, game.pivot.y / height),
			game.pixelsPerUnit, 0, SpriteMeshType.FullRect, game.border);
		sprite.name = "UIRestyle-" + game.name;
		Object.DontDestroyOnLoad(copy);
		Object.DontDestroyOnLoad(sprite);
		return sprite;
	}

	// with the screen log on, both versions are saved so a bad recolour can be tuned
	private static void Save(Texture2D texture, string name) {
		if (!Settings.LogScreens) { return; }
		try {
			string folder = Path.Combine(MelonEnvironment.UserDataDirectory, "UIRestyle", "dump");
			Directory.CreateDirectory(folder);
			File.WriteAllBytes(Path.Combine(folder, name + ".png"), ImageConversion.EncodeToPNG(texture));
		} catch (Exception e) {
			MelonLogger.Warning($"Could not save {name}: {e.Message}");
		}
	}
}
