using System.IO;
using System.IO.Compression;
using System;
using System.Collections.Generic;
using System.Linq;
using UIRestyle.Core;

int failed = 0;
void Check(string actual, string expected) {
	if (actual == expected) { return; }
	failed++;
	Console.WriteLine($"MISMATCH: got \"{actual}\", expected \"{expected}\"");
}

Check(Casing.Apply("PLAY SOCIAL", CaseMode.Title), "Play Social");
Check(Casing.Apply("MONKEY KNOWLEDGE", CaseMode.Title), "Monkey Knowledge");
Check(Casing.Apply("temple of the monkey god", CaseMode.Title), "Temple of the Monkey God");
Check(Casing.Apply("MOAB MAULER II", CaseMode.Title), "M.O.A.B. Mauler II");
Check(Casing.Apply("Pops the MOAB.", CaseMode.Keep), "Pops the M.O.A.B.");
Check(Casing.Apply("MOABs and BFBs", CaseMode.Keep), "M.O.A.B.s and B.F.B.s");
Check(Casing.Apply("MOAB-Class, ZOMG, DDT", CaseMode.Keep), "M.O.A.B.-Class, Z.O.M.G., D.D.T.");
Check(Casing.Apply("XP: 1,438,970", CaseMode.Keep), "XP: 1,438,970");
Check(Casing.Apply("CHIMPS HP DPS", CaseMode.Keep), "CHIMPS HP DPS");
// only the M.O.A.B. classes are dotted; the rest stay whole, in capitals
Check(Casing.Apply("chimps xp", CaseMode.Keep), "CHIMPS XP");
Check(Casing.Apply("BONUS XP AND HP", CaseMode.Title), "Bonus XP and HP");
Check(Casing.Apply("Double HP MOABs", CaseMode.Title), "Double HP M.O.A.B.s");
Check(Casing.Apply("The BAD is bad", CaseMode.Keep), "The B.A.D. is bad");
Check(Casing.Apply("Too Bad, no badge", CaseMode.Keep), "Too Bad, no badge");
Check(Casing.Apply("<color=#BADA55>SELL</color>", CaseMode.Title), "<color=#BADA55>Sell</color>");
Check(Casing.Apply("BLOONS TD 6 BTD6", CaseMode.Title), "Bloons TD 6 BTD6");
Check(Casing.Apply("POPS LEAD BLOONS.", CaseMode.Sentence), "Pops lead bloons.");
Check(Casing.Apply("Already a mixed iOS Sentence", CaseMode.Sentence), "Already a mixed iOS Sentence");
Check(Casing.Apply("GLUE-ON HOSE", CaseMode.Title), "Glue-On Hose");
Check(Casing.Apply("3RD PARTY", CaseMode.Title), "3rd Party");
foreach (var s in new[] { "M.O.A.B. Mauler II", "XP: 5", "Play Social" }) {
	Check(Casing.Apply(Casing.Apply(s, CaseMode.Title), CaseMode.Title), s);
}

// a font that cannot be used: one line saying so, and the game's fonts stay
Check(TextStyles.BrokenFonts(Array.Empty<string>()) ?? "null", "null");
Check(TextStyles.BrokenFonts(new[] { "A.ttf", "B.ttf" }) ?? "null", "Could not use A.ttf, B.ttf; keeping the game's fonts");
var title = TextStyles.For("Btd6FontTitleSDF", "Menu/Title")!;
Check(title.Font.ToString(), "Title");
Check(title.Case.ToString(), "Title");
var body = TextStyles.For("Btd6FontBodySDF", "Menu/Description")!;
Check(body.Font.ToString(), "Body");
Check(body.Case.ToString(), "Sentence");
Check($"{TextStyles.For("Btd6FontTitleSDF", "Login/PlayerName/Text")!.Case}", "Untouched");
// what a player typed or was given comes out letter for letter
foreach (var path in new[] { "DifficultySelectScreen/FriendsPanel/FriendRank/Username", "ScreenBoxer/TitleScreen/PlayerId",
	"Content/Option/NamedMonkeyPanel/Text", "TSMThemeDefault(Clone)/TowerNameText", "MainMenu/PlayerInfo/Name" }) {
	Check($"{path} {TextStyles.For("Btd6FontTitleSDF", path)!.Case}", $"{path} Untouched");
}
Check(Casing.Apply("BAD xp Mr MOAB frosty", CaseMode.Untouched), "BAD xp Mr MOAB frosty");
// letters inside a code are not an abbreviation
Check(Casing.Apply("ZM4BAD7 HP2", CaseMode.Keep), "ZM4BAD7 HP2");
Check($"{TextStyles.For("SomeOtherModFont", "X") is null}", "True");
Check($"{TextStyles.NeedsCondensed(29, 40)}", "True");
Check($"{TextStyles.NeedsCondensed(31, 40)}", "False");
Check(SkinMap.For("SmallPanelWhite") ?? "null", "UiPanel");
Check(SkinMap.For("MainBGPanelBlueNotches") ?? "null", "UiPanelMain");
Check(SkinMap.For("UiBtnSlate") ?? "null", "null");
// finished maps keep a frame of their own for each medal, without the game's tint
Check(SkinMap.For("MainBgPanelHematite(Clone)") ?? "null", "UiMapBlack");
Check(SkinMap.For("MainBGPanelSilver(Clone)") ?? "null", "UiMapSilver");
Check(SkinMap.For("MainBGPanelBronze(Clone)") ?? "null", "UiMapBronze");
Check(SkinMap.IgnoresTint("MainBgPanelHematite").ToString(), "True");
Check(SkinMap.IgnoresTint("MainBGPanelSilver").ToString(), "True");
Check(SkinMap.IgnoresTint("MainBGPanelBronze").ToString(), "True");
Check(SkinMap.For("DartMonkeyIcon") ?? "null", "null");

Check(SkinMap.For("GreenBtnLong") ?? "null", "UiBtnGo");
Check(SkinMap.For("RedBtnLong") ?? "null", "UiBtnStop");
Check(SkinMap.For("YellowBtnLong") ?? "null", "UiBtnWarn");
Check(SkinMap.For("TowerContainerPrimaryLarge") ?? "null", "UiCardPrimary");
Check(SkinMap.For("TowerContainerMilitary") ?? "null", "UiCardMilitary");
Check(SkinMap.For("TowerContainerMagic") ?? "null", "UiCardMagic");
Check(SkinMap.For("TowerContainerSupport") ?? "null", "UiCardSupport");

Check(SkinMap.IsDarkPanel("MainBGPanelBlueNotches").ToString(), "True");
Check(SkinMap.IsDarkPanel("GreenBtnLong").ToString(), "False");

Check(SkinMap.For("BrownPanelSmall") ?? "null", "UiPanel");
Check(SkinMap.For("SmallSquareDarkInner") ?? "null", "UiPanel");
Check(SkinMap.For("StatsTabBlue") ?? "null", "UiPanel");
Check(SkinMap.IsDarkPanel("TitleBannerCommonWhite").ToString(), "True");
Check(SkinMap.IsDarkPanel("TowerContainerMagic").ToString(), "True");
Check(SkinMap.IgnoresTint("SmallPanelWhite").ToString(), "True");
Check(SkinMap.IgnoresTint("GreenBtnLong").ToString(), "False");
Check(TextStyles.For("Btd6FontTitleSDF", "Menu/TowerCard/XpAmount")!.Outline.ToString(), "None");

foreach (var name in new[] { "MainBgPanel", "MainBGPanelBlue", "MainBGPanelBlue(Clone)", "MainPanelStoreBlue", "MapPanel" }) {
	Check(SkinMap.For(name) ?? "null", "UiPanelBig");
}
foreach (var name in new[] { "BlueInsertPanel", "BrownInsertPanel", "InsertPanelWhite", "BlueInsertPanelRound" }) {
	Check(SkinMap.For(name) ?? "null", "UiInset");
}
foreach (var name in new[] { "MainBGPanelGold", "MainBGPanelYellow", "StatsTabYellow" }) {
	Check(SkinMap.For(name) ?? "null", "UiSelected");
}
Check(SkinMap.For("TitleContainer") ?? "null", "UiHeading");
Check(SkinMap.For("BlueBtnSquare") ?? "null", "UiBtnSquare");
Check(SkinMap.IgnoresTint("BrownInsertPanel").ToString(), "True");
Check(SkinMap.IsDarkPanel("InfoContainer").ToString(), "True");

Check(Recolour.LookFor("BackBtn").ToString(), "Button");
Check(Recolour.LookFor("HomeMonkeysBtn").ToString(), "Ring");
Check(Recolour.LookFor("MilitaryBtn").ToString(), "Ring");
Check(Recolour.LookFor("FrameBrick1").ToString(), "Stone");
Check(Recolour.LookFor("BarfillContainer").ToString(), "Slab");
Check(Recolour.LookFor("BloonariusBtnElite").ToString(), "Boss");
// cyan face turns black, the white glyph inside it stays, the white outline turns gold
byte[] row = { 0,0,0,0, 255,255,255,255, 0,200,255,255, 255,255,255,255, 0,200,255,255 };
Recolour.Apply(Look.Button, row, 5, 1);
Check((row[4] > row[6]).ToString(), "True");
Check((row[8] < 40 && row[10] < 50).ToString(), "True");
Check(row[12].ToString() + "," + row[14], "255,255");
Check(Recolour.DarkBox("SmallSquareWhite", 0.22f, 0.13f, 0.06f).ToString(), "True");
Check(Recolour.DarkBox("SmallSquareWhite", 0.5f, 1f, 0f).ToString(), "False");
Check(Recolour.DarkBox("EmptyProfileBanner", 0.48f, 0.77f, 0.95f).ToString(), "True");
Check(Recolour.DarkBox("RibbonWhite", 0.1f, 0.1f, 0.1f).ToString(), "False");

foreach (var (game, skin) in new[] {
	("MainBgPanelParagon", "UiOrnate"), ("InfoContainerParagon", "UiOrnate"), ("InfoContainer", "UiOrnate"),
	("BossPanel", "UiBossPanel"), ("BossFrame", "UiBossFrame"),
	("UpgradeContainerParagon(Clone)", "UiUpgradeParagon"), ("UpgradeContainerSkillParagon(Clone)", "UiUpgradeSkill"),
	("UpgradeContainerTier5(Clone)", "UiUpgradeTier5"), ("UpgradeContainerGrey", "UiUpgradeGrey"),
	("TowerContainerParagonLarge", "UiCardParagon"), ("ParagonBtnLong", "UiBtnParagon") }) {
	Check(SkinMap.For(game) ?? "null", skin);
}
Check(SkinMap.IgnoresTint("MainBgPanelParagon").ToString(), "True");
Check(SkinMap.IsDarkPanel("BossPanel").ToString(), "True");

// ribbons and the achievements board go black and gold too
Check(SkinMap.For("RedRibbonShop") ?? "null", "UiHeading");
Check(Recolour.LookFor("TitleBanner").ToString(), "Plate");
// blue boxes are darkened however bright the blue
Check(Recolour.DarkBox("SmallPanelWhite", 0.38f, 0.58f, 0.85f).ToString(), "True");
Check(Recolour.DarkBox("SmallSquareWhite", 0f, 0.65f, 1f).ToString(), "True");
Check(Recolour.DarkBox("RoundCornerMask", 0.42f, 0.62f, 0.85f).ToString(), "True");
Check(Recolour.DarkBox("GradientUiSmall", 0.38f, 0.58f, 0.85f).ToString(), "True");
Check(Recolour.IsBox("SmallSquareWhite(Clone)").ToString(), "True");
Check(Recolour.IsBox("BackBtn").ToString(), "False");
// labels that ran into their neighbours get less room to fill
foreach (var path in new[] { "Canvas/SettingsScreen/ButtonsBottomRight/SupportTools/Text", "Canvas/SettingsScreen/ButtonsBottomRight/NexusButton/Text" }) {
	Check((TextStyles.For("Btd6FontTitleSDF", path)!.SizeScale < 0.9f).ToString(), "True");
}
Check((TextStyles.For("Btd6FontBodySDF", "UpgradePaths/Path 1 Upgrades/Upgrade/UpgradeButton/UpgradeName")!.SizeScale < 0.9f).ToString(), "True");

foreach (var (name, look) in new[] { ("HeroIconSauda", "Ring"), ("HomeBtn(Clone)", "Button"), ("PrimaryBtn", "Ring"), ("BossChallenge", "Ring"),
	("VortexBtn", "Boss"), ("BossPlayButton", "Boss"), ("Cog1", "Gear"), ("ChainLink2", "Gear"), ("HomeMonkeysBtn", "Ring") }) {
	Check(Recolour.LookFor(name).ToString(), look);
}
Check(SkinMap.For("BossRibbon") ?? "null", "UiHeading");

// pictures drawn in letters: . clear, t tan rim, c cyan, k dark outline, s silver, p purple, g grey stone, d stone crack
static byte[] Draw(string[] rows) {
	var colours = new Dictionary<char, byte[]> {
		['.'] = new byte[] { 0, 0, 0, 0 }, ['t'] = new byte[] { 196, 160, 100, 255 }, ['c'] = new byte[] { 0, 200, 230, 255 },
		['k'] = new byte[] { 20, 20, 30, 255 }, ['s'] = new byte[] { 190, 205, 225, 255 }, ['p'] = new byte[] { 130, 40, 220, 255 },
		['g'] = new byte[] { 45, 60, 78, 255 }, ['d'] = new byte[] { 30, 40, 54, 255 }
	};
	return rows.SelectMany(row => row.SelectMany(c => colours[c])).ToArray();
}
static string At(byte[] rgba, int width, int x, int y) {
	int p = (y * width + x) * 4;
	return rgba[p] < 60 && rgba[p + 2] < 70 ? "black" : rgba[p] > rgba[p + 2] + 50 ? "gold" : "other";
}

var gear = Draw(new[] { "sssss", "spppp", "spppp" });
Recolour.Apply(Look.Gear, gear, 5, 3);
Check(At(gear, 5, 0, 0), "gold");
// a stone block gets a gold edge and keeps its cracks in dull gold
var stone = Draw(new[] { "...........", ".ggggggggg.", ".ggggggggg.", ".ggggggggg.", ".ggggggggg.", ".ggggdgggg.", ".ggggggggg.", ".ggggggggg.", ".ggggggggg.", ".ggggggggg.", "..........." });
Recolour.Apply(Look.Stone, stone, 11, 11);
Check(At(stone, 11, 1, 5), "gold");
Check(At(stone, 11, 5, 4), "black");
Check(At(stone, 11, 5, 5), "gold");

// the medallion: a red sprite on a cyan disc in a tan rim
foreach (var name in new[] { "ModeSelectEasyBtn", "ModeSelectHardBtn", "DeflationBtn", "SandboxBtn", "PatchNotesMonkeyIcon", "BlueRoundPlayBtn", "BTD6Rogue-PlayRogueImage",
	"ApopalypseBtn", "ClicksBtn", "DoubleHpMoabsBtn", "HalfMoneyBtn", "ImpoppableBtn", "ReverseBtn", "PowersInShop-Powers-Button" }) {
	Check(Recolour.LookFor(name).ToString(), "Ring");
}
const int size = 100;
var medal = new byte[size * size * 4];
for (int y = 0; y < size; y++) {
	for (int x = 0; x < size; x++) {
		double r = Math.Sqrt((x - 50.0) * (x - 50.0) + (y - 50.0) * (y - 50.0));
		byte[] colour = Math.Max(Math.Abs(x - 50), Math.Abs(y - 50)) < 10 ? new byte[] { 210, 30, 30, 255 }
			: Math.Max(Math.Abs(x - 50), Math.Abs(y - 50)) < 13 ? new byte[] { 20, 20, 30, 255 }
			: r < 38 ? new byte[] { 0, 200, 230, 255 } : r < 48 ? new byte[] { 196, 160, 100, 255 } : new byte[] { 0, 0, 0, 0 };
		colour.CopyTo(medal, (y * size + x) * 4);
	}
}
// a boss button is the same medallion, found by its silver cog and purple disc
var cog = (byte[])medal.Clone();
for (int i = 0; i < size * size; i++) {
	if (cog[i * 4] == 0 && cog[i * 4 + 1] == 200) { (cog[i * 4], cog[i * 4 + 1], cog[i * 4 + 2]) = (130, 40, 220); }
	if (cog[i * 4] == 196) { (cog[i * 4], cog[i * 4 + 1], cog[i * 4 + 2]) = (190, 205, 225); }
}
Recolour.Apply(Look.Gear, cog, size, size);
Check(At(cog, size, 50, 30), "black");
Check(Enumerable.Range(3, 9).Any(y => At(cog, size, 50, y) == "gold").ToString(), "True");
Check(cog[(50 * size + 50) * 4] + "," + cog[(50 * size + 50) * 4 + 1], "210,30");

// the sprite's own pixels stay, everything else becomes the medallion, clear included
byte[] icon = { 210,30,30,255, 0,200,230,255, 196,160,100,90 };
Medallions.Compose(icon, new byte[] { 1, 0, 0 }, new byte[] { 9,9,9,255, 7,8,11,255, 0,0,0,0 });
Check(string.Join(",", icon), "210,30,30,255,7,8,11,255,0,0,0,0");
// files hold a width, a height and deflated bytes
var packed = new MemoryStream();
packed.Write(new byte[] { 3, 0, 2, 0 });
using (var deflate = new DeflateStream(packed, CompressionLevel.Optimal, true)) { deflate.Write(new byte[] { 1, 2, 3, 4, 5, 6 }); }
packed.Position = 0;
var (wide, high, data) = Medallions.Unpack(packed);
Check($"{wide}x{high}:{string.Join(",", data)}", "3x2:1,2,3,4,5,6");

// a copy the game reuses a name for has its own cut-out, which wins
Stream Packed(byte value) {
	var file = new MemoryStream();
	file.Write(new byte[] { 1, 0, 1, 0 });
	using (var deflate = new DeflateStream(file, CompressionLevel.Optimal, true)) { deflate.Write(value == 2 ? new byte[] { 2, 2, 2, 2 } : new byte[] { value }); }
	file.Position = 0;
	return file;
}
byte[] copy = { 5,5,5,5 };
Medallions.TryApply("Icon(Clone)", copy, 1, 1, file => file == "Icon(Clone).mask" ? Packed(1) : file == "Icon.mask" ? Packed(0) : Packed(2));
Check(copy[0].ToString(), "5");

foreach (var (name, look) in new[] { ("CoOpIcon", "Ring"), ("EventRaceBtn", "Ring"), ("CollectingEventChristmasBtn(Clone)", "Ring"),
	("BlueBtnCircleSmall", "Knob"), ("TowersSidePanelBg_01", "Wood"), ("UpgradesSlideoutBg_02", "Wood"), ("CornerFill", "Wood") }) {
	Check(Recolour.LookFor(name).ToString(), look);
}
foreach (var name in new[] { "RestartBtn", "ShopBtn", "ContinueBtn" }) {
	Check(Recolour.LookFor(name).ToString(), "Button");
}
// a toggle's knob is solid gold, not another black button
byte[] knob = { 0,200,255,255 };
Recolour.Apply(Look.Knob, knob, 1, 1);
Check((knob[0] > knob[2] + 50).ToString(), "True");
// the shop's brown wood goes near black, its highlights a dull gold
byte[] wood = { 170,125,80,255, 250,220,170,255 };
Recolour.Apply(Look.Wood, wood, 2, 1);
Check((wood[0] < 60 && wood[1] < 60).ToString(), "True");
Check((wood[4] > wood[6] + 50).ToString(), "True");

// a name the game uses for two pictures has a cut-out for each, told apart by a rough print of the picture
byte[] white = { 255, 255, 255, 255 }, black = { 0, 0, 0, 255 };
Stream With(byte keep, byte[] of) {
	var file = new MemoryStream();
	file.Write(new byte[] { 1, 0, 1, 0 });
	using (var deflate = new DeflateStream(file, CompressionLevel.Optimal, true)) { deflate.Write(new[] { keep }); deflate.Write(Medallions.Print(of, 1, 1)); }
	file.Position = 0;
	return file;
}
Func<string, Stream?> two = file => file == "Icon.mask" ? With(0, black) : file == "Icon.2.mask" ? With(1, white) : file.EndsWith(".rgba") ? Packed(2) : null;
var shown = (byte[])white.Clone();
Check(Medallions.TryApply("Icon", shown, 1, 1, two).ToString() + shown[0], "True255");
shown = (byte[])black.Clone();
Check(Medallions.TryApply("Icon(Clone)", shown, 1, 1, two).ToString() + shown[0], "True2");
// a third picture under that name is left alone
byte[] grey = { 128, 128, 128, 255 };
Check(Medallions.TryApply("Icon", grey, 1, 1, two).ToString() + grey[0], "False128");
Check(Recolour.IsBox("CircleUi").ToString(), "True");

foreach (var (name, look) in new[] { ("HomeBtnContainer", "Slab"), ("BlueInsertArrowPanel(Clone)", "Slab"), ("BrownInsertArrowPanel", "Slab"),
	("BrownPanel", "Slab"), ("Arrow", "Button"), ("WoodenRoundButton(Clone)", "Ring"), ("AvatarFrame", "Knob"),
	("MapFrameWoodTile", "Wood"), ("MapFrameWoodTileGradient", "Wood"), ("MapFrameWoodEdge", "Knob") }) {
	Check(Recolour.LookFor(name).ToString(), look);
}
Check(SkinMap.For("BrownInsertPanelDark") ?? "null", "UiInset");
// a plate: black face, gold edge, dark outline kept
var plate = new byte[100 * 100 * 4];
for (int i = 0; i < 100 * 100; i++) {
	int x = i % 100, y = i / 100;
	(x < 5 || x > 94 || y < 5 || y > 94 ? new byte[] { 0, 0, 0, 0 } : x == 5 ? new byte[] { 20, 15, 10, 255 } : new byte[] { 230, 190, 120, 255 }).CopyTo(plate, i * 4);
}
Recolour.Apply(Look.Slab, plate, 100, 100);
Check(At(plate, 100, 50, 50), "black");
Check(At(plate, 100, 7, 50), "gold");
Check(At(plate, 100, 5, 50), "black");
// the navy popup and the jukebox's brown go dark; a red cooldown circle does not
Check(Recolour.DarkBox("MainBgPanelWhiteSmall", 0.1f, 0.16f, 0.42f).ToString(), "True");
Check(Recolour.DarkBox("SmallSquareWhiteGradient", 0.52f, 0.4f, 0.22f).ToString(), "True");
Check(Recolour.DarkBox("CircleUi", 0.22f, 0.13f, 0.06f).ToString(), "True");
Check(Recolour.DarkBox("CircleUi", 0.66f, 0f, 0.1f).ToString(), "False");
Check(Recolour.DarkBox("CircleUi", 1f, 1f, 1f).ToString(), "False");

// the Legends icon's cyan symbols are its own art, not the blue disc; its rim is still replaced
using (var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Resources", "Medallions", "LegendsBtn.mask"))) {
	var (w, h, mask) = Medallions.Unpack(file);
	// points from the top left, as fractions of the picture; rows are stored bottom first
	string Kept(float x, float y) => mask[(h - 1 - (int)(y * h)) * w + (int)(x * w)].ToString();
	Check(Kept(0.31f, 0.31f) + Kept(0.69f, 0.31f) + Kept(0.77f, 0.50f), "111");
	Check(Kept(0.04f, 0.50f), "0");
}

// a boss button: the whole frame turns gold, silver top and cyan bottom; the purple disc and the ship stay
var boss = new byte[size * size * 4];
for (int y = 0; y < size; y++) {
	for (int x = 0; x < size; x++) {
		double r = Math.Sqrt((x - 50.0) * (x - 50.0) + (y - 50.0) * (y - 50.0));
		byte[] colour = r < 5 ? new byte[] { 190, 205, 225, 255 } : r < 14 ? new byte[] { 0, 200, 230, 255 } : r < 18 ? new byte[] { 20, 20, 30, 255 }
			: r < 36 ? new byte[] { 130, 40, 220, 255 } : r >= 48 ? new byte[] { 0, 0, 0, 0 } : y < 50 ? new byte[] { 190, 205, 225, 255 } : new byte[] { 0, 200, 230, 255 };
		colour.CopyTo(boss, (y * size + x) * 4);
	}
}
var ship = (byte[])boss.Clone();
Recolour.Apply(Look.Boss, boss, size, size);
Check(At(boss, size, 50, 8) + "," + At(boss, size, 50, 92), "gold,gold");
// the frame is engraved: a groove is darker than the gold just inside it
Check((boss[(50 * size + 12) * 4] < boss[(50 * size + 9) * 4]).ToString(), "True");
foreach (var (x, y) in new[] { (50, 50), (50, 40), (50, 25) }) {
	Check(string.Join(",", boss.Skip((y * size + x) * 4).Take(3)), string.Join(",", ship.Skip((y * size + x) * 4).Take(3)));
}

// cut-outs checked by hand: 1 is art that must stay, 0 is the old disc or rim; points on a 900 wide sheet
foreach (var (name, points, expected) in new[] {
	("MagicBtn", "350,230 650,150 450,450", "011"), ("SupportBtn", "170,600 720,620 400,430", "001"),
	("MilitaryBtn", "600,630 600,250 150,120", "011"), ("MapIntermediateBtn", "350,650 442,150 450,600", "011"),
	("MapBeginnerBtn", "600,300 300,300 560,500", "011"), ("CoOpIcon", "350,150 60,400 790,250", "011"),
	("ModeSelectEasyBtn", "230,690 200,450 750,500", "011"), ("HomeInstaPowersBtn", "450,100 600,150 250,700", "011"),
	// found by comparing with the blank button
	("StoreBtn", "433,127 235,187", "01"), ("OptionsBtn", "382,160", "1"), ("AchievementsBtn", "778,454 775,559", "01"),
	("TrophyStoreBtn", "769,568 172,424", "01"), ("OdysseyEventBtn", "724,427 181,700", "01"), ("EventRaceBtn", "151,211", "1"),
	("CollectingEventFireworksBtn", "553,745 274,565", "01"),
	// outlined by hand: art, then the button left in a gap by the automatic cut
	("SandboxBtn", "450,780 560,130 180,250 735,400", "1100"), ("VortexEventIcon", "450,550 640,175 520,130 450,790", "1100"),
	("ContestedTerritoryEventBtn", "450,200 450,700 180,640 400,65", "1100"), ("BloonsTD6 Mod Helper-ModsBtn", "290,390 600,500 390,600 640,700", "1100"),
	("BossChallenge", "200,250 560,700 500,85 815,280", "1100"),
	("PowersInShop-Powers-Button", "400,200 800,420 230,520 480,800 565,680", "11000"),
	// the mode screen's own pictures
	("MilitaryBtn.2", "450,300 200,650 550,700 100,300", "1100"), ("MagicBtn.2", "440,150 300,650 250,780 800,500", "1100"),
	("ApopalypseBtn", "450,300 480,810 170,600 800,450 690,620 220,640", "110000"), ("ReverseBtn", "300,450 550,450 450,250 450,700", "1100"),
	("HalfMoneyBtn", "200,500 650,450 640,150 200,190", "1100"), ("DoubleHpMoabsBtn", "450,200 300,600 220,300 760,400 565,400", "11000"),
	("ClicksBtn", "250,400 500,620 170,620 450,865 850,300", "11100"), ("ImpoppableBtn", "450,300 450,700 450,820 80,300", "1100"),
	// a hole cut in the gear, button left beside the monkey, the sandbox and the rogue picture
	("OptionsBtn", "450,565 350,450 450,450 30,450 450,850", "11000"), ("HomeMonkeysBtn", "500,400 800,570 800,300 180,200", "1100"),
	("BTD6Rogue-PlayRogueImage", "600,450 220,500 330,200 180,780 800,150", "11100") }) {
	using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Resources", "Medallions", name + ".mask"));
	var (w, h, mask) = Medallions.Unpack(file);
	Check(name + " " + string.Concat(points.Split(' ').Select(p => p.Split(',')).Select(p => mask[(h - 1 - int.Parse(p[1]) * h / 900) * w + int.Parse(p[0]) * w / 900].ToString())), name + " " + expected);
}

Console.WriteLine(failed == 0 ? "All checks passed" : $"{failed} checks failed");
Environment.ExitCode = failed == 0 ? 0 : 1;
