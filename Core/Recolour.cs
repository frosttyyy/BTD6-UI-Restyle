using System;
using System.Collections.Generic;
using System.Linq;

namespace UIRestyle.Core;

public enum Look { None, Button, Ring, Plate, Stone, Gear, Boss, Knob, Wood, Slab }

// Turns the game's own art black and gold. Nothing is redrawn: each pixel keeps its shading.
public static class Recolour {
	// buttons with a flat coloured face and a white glyph
	private static readonly HashSet<string> Buttons = new() {
		"BackBtn", "BackupBtn", "ProfileBtn", "BlueBtn", "BlueBtnLong", "SettingsBtn",
		"ArrowHideBtn", "Arrow", "RestartBtn", "ShopBtn", "ContinueBtn", "BloonsBtn", "PurpleBtnLong", "TwitchBtnSquare", "InfoBtn", "ExitGameBtn", "HomeBtn"
	};
	// round icons: the disc and rim behind the art become one ornate black and gold medallion
	private static readonly HashSet<string> Rings = new() {
		"StoreBtn", "MailBoxBtn", "MilitaryBtn", "MagicBtn", "SupportBtn", "PrimaryBtn", "OptionsBtn", "AchievementsBtn",
		"TrophyStoreBtn", "MapBeginnerBtn", "MapIntermediateBtn", "MapAdvancedBtn", "MapExpertBtn", "LegendsBtn",
		"LegendsBtnFeatureFrontier", "BloonsTD6 Mod Helper-ModsBtn", "BossChallenge", "CoOpIcon", "VortexEventIcon",
		"ModeSelectEasyBtn", "ModeSelectMediumBtn", "ModeSelectHardBtn", "DeflationBtn", "SandboxBtn", "PowersBtn",
		"PatchNotesMonkeyIcon", "BlueRoundPlayBtn", "AlternateBloonsBtn", "BTD6Rogue-PlayRogueImage",
		"WoodenRoundButton", "ApopalypseBtn", "ClicksBtn", "DoubleHpMoabsBtn", "HalfMoneyBtn", "ImpoppableBtn", "ReverseBtn",
		"PowersInShop-Powers-Button"
	};
	// the silver cogs and chains of the boss screens, and the buttons framed by them
	private static readonly string[] Bosses = { "Bloonarius", "Lych", "Vortex", "Dreadbloon", "Phayze", "Blastapopoulos", "Diamondback" };
	private static readonly HashSet<string> Stones = new() {
		"FrameBrick1", "CornerBrick", "GatePanel", "GateStripHoriz", "GateStripVert", "GateSpike"
	};
	private static readonly HashSet<string> Boxes = new() {
		"SmallSquareWhite", "SmallPanelWhite", "InsertPanelWhite", "EmptyProfileBanner",
		// the profile header
		"RoundCornerMask", "GradientUiSmall",
		// the paragon popup, the jukebox
		"MainBgPanelWhiteSmall", "SmallSquareWhiteGradient", "CircleUi"
	};

	public static Look LookFor(string name) {
		name = name.Replace("(Clone)", "");
		if (Buttons.Contains(name)) { return Look.Button; }
		if (name == "BossPlayButton" || Bosses.Any(boss => name == boss + "Btn" || name == boss + "BtnElite")) { return Look.Boss; }
		if (name is "Cog1" or "ChainLink1" or "ChainLink2") { return Look.Gear; }
		if (Rings.Contains(name) || name.StartsWith("HeroIcon") || name.Contains("Event") && name.EndsWith("Btn") || name.StartsWith("Home") && name.EndsWith("Btn")) { return Look.Ring; }
		if (name is "BlueBtnCircleSmall" or "AvatarFrame" or "MapFrameWoodEdge") { return Look.Knob; }
		// plates and strips under menu items, upgrade slots
		if (name is "BarfillContainer" or "BarfillVeteranContainer" or "HomeBtnContainer" or "BlueInsertArrowPanel" or "BrownInsertArrowPanel" or "BrownPanel") {
			return Look.Slab;
		}
		// the shop's wooden side panel
		if (name.StartsWith("TowersSidePanelBg_") || name.StartsWith("UpgradesSlideoutBg") || name == "CornerFill" || name.StartsWith("MapFrameWoodTile")) { return Look.Wood; }
		if (Stones.Contains(name)) { return Look.Stone; }
		return name == "TitleBanner" ? Look.Plate : Look.None;
	}

	public static bool IsBox(string name) => Boxes.Contains(name.Replace("(Clone)", ""));

	// plain boxes the game tints brown or blue; other bright tints are meters, selections and white text boxes
	public static bool DarkBox(string name, float r, float g, float b) {
		// the jukebox's round brown buttons; other circles are cooldowns and masks
		if (name.Replace("(Clone)", "") == "CircleUi") { return r < 0.3f && r > b + 0.04f; }
		if (!IsBox(name)) { return false; }
		float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
		bool blue = b - r > 0.2f && b >= g;
		return name == "EmptyProfileBanner" || blue || max < 0.75f && max - min > 0.04f;
	}

	// rgba: four bytes a pixel, row after row
	public static void Apply(Look look, byte[] rgba, int width, int height) {
		if (look == Look.Ring) { return; } // see Medallions
		if (look == Look.Gear) {
			Medallion(look, rgba, width, height);
			return;
		}
		if (look == Look.Boss) {
			BossFrame(rgba, width, height);
			return;
		}
		var outline = look == Look.Button ? Outline(rgba, width, height) : null;
				var edge = look == Look.Stone ? Edge(rgba, width, height) : null;
		var around = look == Look.Stone ? Local(rgba, width, height) : null;
		var band = look == Look.Slab ? Edge(rgba, width, height, Math.Max(3, width / 25)) : null;
		for (int i = 0; i < width * height; i++) {
			int p = i * 4;
			var (hue, sat, val) = Hsv(rgba[p], rgba[p + 1], rgba[p + 2]);
			bool tan = hue is >= 25 and <= 55 && sat is >= 0.25f and <= 0.68f && val is >= 0.45f and <= 0.92f;
			switch (look) {
				case Look.Slab:
					// the picture's own dark outline stays outside the gold
					if (band![i] && val >= 0.18f) { Gold(rgba, p, val); } else { Black(rgba, p, val); }
					break;
				case Look.Knob:
					Gold(rgba, p, val);
					break;
				case Look.Wood:
					if (val > 0.85f) { Blend(rgba, p, (val - 0.85f) / 0.15f, 138, 106, 18, 184, 144, 31); }
					else { Blend(rgba, p, val, 6, 7, 10, 40, 40, 46); }
					break;
				case Look.Button:
					if (outline![i]) { Gold(rgba, p, val); } else if (sat > 0.45f) { Black(rgba, p, val); }
					break;
				case Look.Plate:
					if (hue is >= 15 and <= 55 && sat > 0.2f) { if (val > 0.72f) { Gold(rgba, p, val); } else { Black(rgba, p, val); } }
					break;
				case Look.Stone:
					// a gold bevel round the block, its cracks a duller gold, the face black
					if (edge![i]) { Blend(rgba, p, Math.Min(1f, val * 2.6f), 94, 68, 8, 239, 211, 106); }
					else if (val > 0.72f) { Gold(rgba, p, val); }
					else if (val < around![i] - 0.025f) { Blend(rgba, p, val * 2.5f, 74, 52, 8, 190, 152, 50); }
					else { Black(rgba, p, val); }
					break;
			}
		}
	}

	// gold with more contrast than the game's tan, so a rim reads as gold rather than wood
	private static void Rim(byte[] rgba, int p, float val) => Blend(rgba, p, Math.Clamp((val - 0.45f) / 0.5f, 0f, 1f), 122, 86, 6, 255, 222, 96);

	// The cog round a boss button: silver above, cyan below. The boss inside uses the same colours,
	// so only areas lying mostly round the outside are the cog.
	private static void BossFrame(byte[] rgba, int width, int height) {
		var colour = new bool[width * height];
		var distance = new float[width * height];
		for (int i = 0; i < width * height; i++) {
			var (hue, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			float dx = (i % width - width / 2f) / (width / 2f), dy = (i / width - height / 2f) / (height / 2f);
			distance[i] = (float)Math.Sqrt(dx * dx + dy * dy);
			colour[i] = rgba[i * 4 + 3] > 40 && hue is >= 180 and <= 235 && sat >= 0.04f && val > 0.45f;
		}
		var seen = new bool[width * height];
		var area = new List<int>();
		var todo = new Stack<int>();
		for (int start = 0; start < width * height; start++) {
			if (!colour[start] || seen[start]) { continue; }
			area.Clear();
			seen[start] = true;
			todo.Push(start);
			while (todo.Count > 0) {
				int i = todo.Pop();
				area.Add(i);
				foreach (int n in Around(i, width, height)) {
					if (colour[n] && !seen[n]) { seen[n] = true; todo.Push(n); }
				}
			}
			if (area.Count(i => distance[i] >= 0.6f) < area.Count * 0.75f) { continue; }
			foreach (int i in area) {
				var (_, _, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
				Rim(rgba, i * 4, val);
				// two engraved grooves round the cog
				if (distance[i] is >= 0.75f and < 0.78f or >= 0.86f and < 0.875f) {
					Blend(rgba, i * 4, 0.55f, rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2], 40, 28, 4);
				}
			}
		}
	}

	// The sprite's own disc and rim are found and redrawn; whatever is on top of them stays as it was.
	private static void Medallion(Look look, byte[] rgba, int width, int height) {
		var backdrop = Backdrop(look, rgba, width, height);
		int left = width, right = -1, top = height, bottom = -1;
		for (int i = 0; i < width * height; i++) {
			if (!backdrop[i]) { continue; }
			int x = i % width, y = i / width;
			(left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
		}
		float cx = (left + right) / 2f, cy = (top + bottom) / 2f;
		float rx = Math.Max(1f, (right - left) / 2f), ry = Math.Max(1f, (bottom - top) / 2f);
		// the sprite usually hides the bottom of the disc, so take its shape from the top
		if (ry < rx) { (cy, ry) = (top + rx, rx); }

		var colour = new bool[width * height];
		var distance = new float[width * height];
		for (int i = 0; i < width * height; i++) {
			var (hue, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			float dx = (i % width - cx) / rx, dy = (i / width - cy) / ry;
			distance[i] = (float)Math.Sqrt(dx * dx + dy * dy);
			colour[i] = rgba[i * 4 + 3] > 40 && !backdrop[i] && (look == Look.Gear
				? hue is >= 185 and <= 235 && sat is >= 0.04f and <= 0.5f && val > 0.45f
				: hue is >= 25 and <= 62 && sat is >= 0.12f and <= 0.68f && val >= 0.45f);
		}

		if (right >= 0 && Fit(colour, backdrop, width, height) is var (fx, fy, radius) && radius > 0) {
			(cx, cy, rx, ry) = (fx, fy, radius, radius);
			for (int i = 0; i < width * height; i++) {
				float dx = (i % width - cx) / rx, dy = (i / width - cy) / ry;
				distance[i] = (float)Math.Sqrt(dx * dx + dy * dy);
			}
		}

		// The rim is the areas of its colour that stay round the outside of the disc. The sprite's
		// own gold is shut off from them by its dark outline and mostly lies over the disc.
		var frame = new bool[width * height];
		var reach = new List<float>();
		var turns = new HashSet<int>();
		var seen = new bool[width * height];
		var area = new List<int>();
		var todo = new Stack<int>();
		for (int start = 0; start < width * height && right >= 0; start++) {
			if (!colour[start] || seen[start]) { continue; }
			area.Clear();
			int outside = 0;
			seen[start] = true;
			todo.Push(start);
			while (todo.Count > 0) {
				int i = todo.Pop();
				area.Add(i);
				if (distance[i] is >= 0.92f and <= 1.5f) { outside++; }
				foreach (int n in Around(i, width, height)) {
					if (colour[n] && !seen[n]) { seen[n] = true; todo.Push(n); }
				}
			}
			if (outside < area.Count * 0.7f) { continue; }
			foreach (int i in area) {
				if (distance[i] is < 0.98f or > 1.45f) { continue; }
				frame[i] = true;
				reach.Add(distance[i]);
				turns.Add((int)((Math.Atan2(i / width - cy, i % width - cx) + Math.PI) / (Math.PI * 2) * 36) % 36);
			}
		}

		// the rim's saturated gold, low on the disc, joins the tan it touches
		var grown = new Stack<int>(Enumerable.Range(0, width * height).Where(i => frame[i]));
		while (look == Look.Ring && grown.Count > 0) {
			foreach (int n in Around(grown.Pop(), width, height)) {
				if (frame[n] || backdrop[n] || rgba[n * 4 + 3] <= 40 || distance[n] is < 0.98f or > 1.45f) { continue; }
				var (hue, sat, val) = Hsv(rgba[n * 4], rgba[n * 4 + 1], rgba[n * 4 + 2]);
				if (hue is >= 25 and <= 62 && sat > 0.68f && val >= 0.45f) { frame[n] = true; grown.Push(n); }
			}
		}

		// no rim most of the way round means this is not a disc: only its tan or silver turns gold
		bool medallion = turns.Count >= 16;
		for (int i = 0; i < width * height; i++) {
			// a boss cog's teeth and chains are silver wherever they are
			if (!colour[i] || frame[i] && medallion) { continue; }
			var (_, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			if (look == Look.Gear || !medallion && sat is >= 0.25f and <= 0.68f && val <= 0.92f) { Rim(rgba, i * 4, val); }
		}
		if (!medallion) { return; }
		reach.Sort();
		float outer = Math.Max(1.1f, reach.Count == 0 ? 0f : reach[reach.Count * 19 / 20]);

		for (int i = 0; i < width * height; i++) {
			if (!backdrop[i] && !frame[i]) { continue; }
			double angle = Math.Atan2((i / width - cy) / ry, (i % width - cx) / rx);
			if (backdrop[i]) { Inside(rgba, i * 4, distance[i], angle); }
			else { Band(rgba, i * 4, Math.Clamp((distance[i] - 1f) / (outer - 1f), 0f, 1f), angle, distance[i], rx); }
		}
	}

	// The circle through the places where the rim's colour meets the disc's. An arc of it is
	// enough, so it holds when the sprite hides most of the disc. Radius 0 if there is too little.
	private static (float X, float Y, float Radius) Fit(bool[] rim, bool[] disc, int width, int height) {
		int reach = Math.Max(2, width / 60);
		var points = new List<(double X, double Y)>();
		for (int i = 0; i < width * height; i++) {
			if (!rim[i]) { continue; }
			int x = i % width, y = i / width;
			for (int d = 1; d <= reach; d++) {
				if (x >= d && disc[i - d] || x + d < width && disc[i + d] || y >= d && disc[i - d * width] || y + d < height && disc[i + d * width]) {
					points.Add((x, y));
					break;
				}
			}
		}
		(float, float, float) circle = (0f, 0f, 0f);
		for (int round = 0; round < 4 && points.Count >= 30; round++) {
			double mx = points.Average(p => p.X), my = points.Average(p => p.Y);
			double uu = 0, uv = 0, vv = 0, a = 0, b = 0;
			foreach (var (x, y) in points) {
				double u = x - mx, v = y - my;
				(uu, uv, vv) = (uu + u * u, uv + u * v, vv + v * v);
				(a, b) = (a + u * (u * u + v * v) / 2, b + v * (u * u + v * v) / 2);
			}
			double det = uu * vv - uv * uv;
			if (Math.Abs(det) < 1e-6) { break; }
			double cu = (a * vv - b * uv) / det, cv = (b * uu - a * uv) / det;
			double r = Math.Sqrt(cu * cu + cv * cv + (uu + vv) / points.Count);
			circle = ((float)(mx + cu), (float)(my + cv), (float)r);
			points = points.Where(p => Math.Abs(Math.Sqrt(Math.Pow(p.X - mx - cu, 2) + Math.Pow(p.Y - my - cv, 2)) - r) < r * (0.12 - round * 0.025)).ToList();
		}
		bool central = Math.Abs(circle.Item1 - width / 2f) < width * 0.1f && Math.Abs(circle.Item2 - height / 2f) < height * 0.12f;
		return central && circle.Item3 > width * 0.3f && circle.Item3 < width * 0.46f ? circle : (0f, 0f, 0f);
	}

	// black, faint gold rays, and a fine gold line with a dot every eighth of a turn
	private static void Inside(byte[] rgba, int p, float r, double angle) {
		if (r is >= 0.82f and <= 0.87f) { Set(rgba, p, 168, 132, 40); return; }
		if (r is > 0.89f and <= 0.95f && Math.Cos(angle * 8) > 0.985) { Set(rgba, p, 239, 211, 106); return; }
		float t = Math.Clamp(r, 0f, 1f);
		Blend(rgba, p, t, 38, 36, 42, 6, 7, 10);
		if (r < 0.82f && Math.Sin(angle * 16) > 0.3) {
			Blend(rgba, p, 0.16f * (1f - t * 0.5f), rgba[p], rgba[p + 1], rgba[p + 2], 239, 200, 80);
		}
	}

	// gold lit from above, two engraved grooves, a ring of beads and a stone at each quarter
	private static void Band(byte[] rgba, int p, float t, double angle, float r, float rx) {
		float light = (float)(0.5 - 0.5 * Math.Sin(angle));
		float lift = t < 0.5f ? light : 1f - light;
		Blend(rgba, p, 0.25f + 0.65f * lift, 104, 74, 8, 255, 226, 110);
		double quarter = angle - Math.Round(angle / (Math.PI / 2)) * (Math.PI / 2);
		double along = Math.Abs(quarter) * r * rx, across = Math.Abs(t - 0.5f) * 0.28 * rx;
		if (along + across < rx * 0.11) {
			if (along + across > rx * 0.08) { Set(rgba, p, 40, 28, 4); }
			else if (quarter < 0 == t < 0.5f) { Set(rgba, p, 255, 250, 222); }
			else { Set(rgba, p, 232, 186, 62); }
		}
		else if (t < 0.08f || t is > 0.2f and < 0.29f || t is > 0.74f and < 0.83f) { Blend(rgba, p, 0.62f, rgba[p], rgba[p + 1], rgba[p + 2], 40, 28, 4); }
		else if (t is > 0.34f and < 0.68f) {
			if (Math.Cos(angle * 36) > 0.55) { Blend(rgba, p, 0.3f + 0.6f * light, 200, 158, 40, 255, 248, 204); }
			else { Blend(rgba, p, 0.35f, rgba[p], rgba[p + 1], rgba[p + 2], 40, 28, 4); }
		}
	}

	private static void Set(byte[] rgba, int p, byte r, byte g, byte b) => (rgba[p], rgba[p + 1], rgba[p + 2]) = (r, g, b);

	// The coloured disc behind a round icon. It is the areas of one colour that reach the rim:
	// the same colour inside the art is shut off by the art's dark outline.
	private static bool[] Backdrop(Look look, byte[] rgba, int width, int height) {
		var match = new bool[width * height];
		var rim = new bool[width * height];
		var hues = new int[36];
		for (int i = 0; i < width * height; i++) {
			var (hue, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			rim[i] = rgba[i * 4 + 3] > 40 && (look == Look.Gear
				? hue is >= 185 and <= 235 && sat is >= 0.04f and <= 0.5f && val > 0.45f
				: hue is >= 25 and <= 55 && sat is >= 0.25f and <= 0.68f && val is >= 0.45f and <= 0.92f);
		}
		for (int i = 0; i < width * height; i++) {
			var (hue, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			if (rgba[i * 4 + 3] > 40 && !rim[i] && sat > 0.5f && val > 0.45f && hue >= 70 && Around(i, width, height).Any(n => rim[n])) { hues[(int)hue / 10 % 36]++; }
		}
		int best = Array.IndexOf(hues, hues.Max());
		for (int i = 0; i < width * height; i++) {
			var (hue, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
			if (rgba[i * 4 + 3] <= 40 || val <= 0.3f) { continue; }
			bool main = hues[best] > 0 && sat > 0.15f && Math.Abs(hue - (best * 10 + 5)) <= 19;
			// the support and powers icons sit on orange, which the game paints nearly solid
			bool orange = look == Look.Ring && hues.Max() == 0 && hue is >= 22 and <= 45 && sat > 0.45f && val > 0.85f;
			match[i] = !rim[i] && (main || orange);
		}
		var found = new bool[width * height];
		var seen = new bool[width * height];
		var area = new List<int>();
		var todo = new Stack<int>();
		for (int start = 0; start < width * height; start++) {
			if (!match[start] || seen[start]) { continue; }
			area.Clear();
			int touching = 0;
			seen[start] = true;
			todo.Push(start);
			while (todo.Count > 0) {
				int i = todo.Pop();
				area.Add(i);
				foreach (int n in Around(i, width, height)) {
					if (rim[n]) { touching++; }
					if (match[n] && !seen[n]) { seen[n] = true; todo.Push(n); }
				}
			}
			if (touching == 0) { continue; }
			foreach (int i in area) { found[i] = true; }
		}
		return found;
	}

	private static IEnumerable<int> Around(int i, int width, int height) {
		int x = i % width, y = i / width;
		if (x > 0) { yield return i - 1; }
		if (x < width - 1) { yield return i + 1; }
		if (y > 0) { yield return i - width; }
		if (y < height - 1) { yield return i + width; }
	}

	// pixels within a few of the clear surround
	private static bool[] Edge(byte[] rgba, int width, int height, int thickness = 0) {
		var found = new bool[width * height];
		var ring = new List<int>();
		for (int i = 0; i < width * height; i++) {
			if (rgba[i * 4 + 3] < 40) { ring.Add(i); }
		}
		var seen = new bool[width * height];
		foreach (int i in ring) { seen[i] = true; }
		// a block that runs off the picture is edged there too
		if (ring.Count > 0) {
			for (int i = 0; i < width * height; i++) {
				int x = i % width, y = i / width;
				if ((x == 0 || y == 0 || x == width - 1 || y == height - 1) && rgba[i * 4 + 3] >= 40) { ring.Add(i); found[i] = true; }
			}
			foreach (int i in ring) { seen[i] = true; }
		}
		for (int step = thickness > 0 ? thickness : Math.Max(1, width / 70); step > 0; step--) {
			var next = new List<int>();
			foreach (int i in ring) {
				foreach (int n in Around(i, width, height)) {
					if (seen[n]) { continue; }
					seen[n] = found[n] = true;
					next.Add(n);
				}
			}
			ring = next;
		}
		return found;
	}

	// How light each pixel's surroundings are. A stone is shaded from top to bottom, so a crack
	// is what is darker than the stone around it, not darker than the whole block.
	private static float[] Local(byte[] rgba, int width, int height) {
		var sum = new double[(width + 1) * (height + 1)];
		var count = new int[(width + 1) * (height + 1)];
		int row = width + 1;
		for (int y = 0; y < height; y++) {
			for (int x = 0; x < width; x++) {
				int p = (y * width + x) * 4, to = (y + 1) * row + x + 1;
				bool solid = rgba[p + 3] > 40;
				double val = solid ? Math.Max(rgba[p], Math.Max(rgba[p + 1], rgba[p + 2])) / 255.0 : 0;
				sum[to] = val + sum[to - 1] + sum[to - row] - sum[to - row - 1];
				count[to] = (solid ? 1 : 0) + count[to - 1] + count[to - row] - count[to - row - 1];
			}
		}
		int reach = Math.Max(2, width / 30);
		var found = new float[width * height];
		for (int y = 0; y < height; y++) {
			for (int x = 0; x < width; x++) {
				int left = Math.Max(0, x - reach), right = Math.Min(width, x + reach + 1);
				int top = Math.Max(0, y - reach) * row, bottom = Math.Min(height, y + reach + 1) * row;
				int solid = count[bottom + right] - count[bottom + left] - count[top + right] + count[top + left];
				found[y * width + x] = solid == 0 ? 0f : (float)((sum[bottom + right] - sum[bottom + left] - sum[top + right] + sum[top + left]) / solid);
			}
		}
		return found;
	}

	// the white edge of a button: white reached from outside without crossing the coloured face
	private static bool[] Outline(byte[] rgba, int width, int height) {
		var found = new bool[width * height];
		var seen = new bool[width * height];
		var todo = new Stack<int>();
		for (int i = 0; i < width * height; i++) {
			int x = i % width, y = i / width;
			bool clear = rgba[i * 4 + 3] < 40;
			bool edge = height > 1 && (x == 0 || y == 0 || x == width - 1 || y == height - 1);
			if (clear || edge && White(rgba, i)) { seen[i] = true; todo.Push(i); found[i] = !clear; }
		}
		while (todo.Count > 0) {
			int i = todo.Pop(), x = i % width, y = i / width;
			foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) }) {
				if (nx < 0 || ny < 0 || nx >= width || ny >= height) { continue; }
				int n = ny * width + nx;
				if (seen[n] || !White(rgba, n)) { continue; }
				seen[n] = found[n] = true;
				todo.Push(n);
			}
		}
		return found;
	}

	private static bool White(byte[] rgba, int i) {
		var (_, sat, val) = Hsv(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]);
		return sat < 0.3f && val > 0.6f;
	}

	private static void Gold(byte[] rgba, int p, float val) => Blend(rgba, p, val, 94, 68, 8, 239, 211, 106);

	private static void Black(byte[] rgba, int p, float val) => Blend(rgba, p, val, 5, 6, 9, 30, 34, 44);

	private static void Blend(byte[] rgba, int p, float t, int r0, int g0, int b0, int r1, int g1, int b1) {
		rgba[p] = (byte)(r0 + (r1 - r0) * t);
		rgba[p + 1] = (byte)(g0 + (g1 - g0) * t);
		rgba[p + 2] = (byte)(b0 + (b1 - b0) * t);
	}

	private static (float Hue, float Sat, float Val) Hsv(byte r, byte g, byte b) {
		int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
		float d = max - min;
		float hue = d == 0 ? 0 : max == r ? 60 * ((g - b) / d) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
		return (hue < 0 ? hue + 360 : hue, max == 0 ? 0 : d / max, max / 255f);
	}
}
