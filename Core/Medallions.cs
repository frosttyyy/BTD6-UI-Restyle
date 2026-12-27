using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace UIRestyle.Core;

// Round icons: one ornate black and gold medallion with the icon's sprite placed on top.
// Which pixels are sprite is worked out ahead of time by tools/medallions.py.
public static class Medallions {
	// false leaves the picture alone: an icon with no cut-out for this picture
	public static bool TryApply(string name, byte[] rgba, int width, int height, Func<string, Stream?> open) {
		using var art = open($"medallion-{width}x{height}.rgba");
		if (art == null) { return false; }
		var plain = name.Replace("(Clone)", "");
		byte[]? print = null;
		foreach (var file in new[] { name + ".mask", name + ".2.mask", plain + ".mask", plain + ".2.mask" }) {
			using var mask = open(file);
			if (mask == null) { continue; }
			var (w, h, data) = Unpack(mask);
			if (w != width || h != height || data.Length < w * h) { continue; }
			// what follows the cut-out is the print of the picture it was made from
			if (data.Length > w * h && !Alike(data, w * h, print ??= Print(rgba, width, height))) { continue; }
			Compose(rgba, data.AsSpan(0, w * h).ToArray(), Unpack(art).Data);
			return true;
		}
		return false;
	}

	// the average colour of each of 16 cells covering the middle half of the picture
	public static byte[] Print(byte[] rgba, int width, int height) {
		var print = new byte[48];
		for (int cell = 0; cell < 16; cell++) {
			int x0 = width / 4 + cell % 4 * width / 8, x1 = Math.Max(x0 + 1, width / 4 + (cell % 4 + 1) * width / 8);
			int y0 = height / 4 + cell / 4 * height / 8, y1 = Math.Max(y0 + 1, height / 4 + (cell / 4 + 1) * height / 8);
			for (int c = 0; c < 3; c++) {
				long sum = 0;
				for (int y = y0; y < y1; y++) {
					for (int x = x0; x < x1; x++) { sum += rgba[(y * width + x) * 4 + c]; }
				}
				print[cell * 3 + c] = (byte)(sum / ((x1 - x0) * (y1 - y0)));
			}
		}
		return print;
	}

	private static bool Alike(byte[] data, int from, byte[] print) {
		int off = 0;
		for (int i = 0; i < print.Length; i++) { off += Math.Abs(data[from + i] - print[i]); }
		return off <= 12 * print.Length;
	}

	public static void Compose(byte[] rgba, byte[] sprite, byte[] art) {
		for (int i = 0; i < sprite.Length; i++) {
			if (sprite[i] == 0) { Array.Copy(art, i * 4, rgba, i * 4, 4); }
		}
	}

	public static (int Width, int Height, byte[] Data) Unpack(Stream file) {
		var size = new byte[4];
		file.Read(size, 0, 4);
		using var deflate = new DeflateStream(file, CompressionMode.Decompress, true);
		var data = new MemoryStream();
		deflate.CopyTo(data);
		return (size[0] | size[1] << 8, size[2] | size[3] << 8, data.ToArray());
	}

	public static Stream? Embedded(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream("UIRestyle.Resources.Medallions." + name);
}
