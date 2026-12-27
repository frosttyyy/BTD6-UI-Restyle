using System;
using HarmonyLib;
using Il2CppTMPro;
using MelonLoader;

namespace UIRestyle;

// one bad label is reported and skipped; repeated failures turn text restyling off
internal static class TextGuard {
	private static int failures;
	private static bool busy;

	public static void Run(Action action) {
		if (failures >= 25 || busy) { return; }
		try {
			busy = true;
			action();
		} catch (Exception e) {
			if (++failures == 1) { MelonLogger.Error("Text restyle failed on a label: " + e); }
			if (failures == 25) { MelonLogger.Error("Text restyle failed 25 times, keeping the game's text"); }
		} finally {
			busy = false;
		}
	}
}

[HarmonyPatch(typeof(TextMeshProUGUI), nameof(TextMeshProUGUI.OnEnable))]
internal static class TextShown {
	[HarmonyPostfix]
	private static void Postfix(TextMeshProUGUI __instance) => TextGuard.Run(() => TextSkinner.Apply(__instance));
}

[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
internal static class TextChanged {
	[HarmonyPrefix]
	private static void Prefix(TMP_Text __instance, ref string value) {
		string recased = value;
		TextGuard.Run(() => recased = TextSkinner.Recase(__instance, recased));
		value = recased;
	}

	[HarmonyPostfix]
	private static void Postfix(TMP_Text __instance) => TextGuard.Run(() => TextSkinner.Fit(__instance));
}

[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.SetText), typeof(string), typeof(bool))]
internal static class TextSetSynced {
	[HarmonyPrefix]
	private static void Prefix(TMP_Text __instance, ref string sourceText) {
		string recased = sourceText;
		TextGuard.Run(() => recased = TextSkinner.Recase(__instance, recased));
		sourceText = recased;
	}

	[HarmonyPostfix]
	private static void Postfix(TMP_Text __instance) => TextGuard.Run(() => TextSkinner.Fit(__instance));
}

[HarmonyPatch]
internal static class TextMaterialChanged {
	[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.fontMaterial), MethodType.Setter)]
	[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.fontSharedMaterial), MethodType.Setter)]
	[HarmonyPostfix]
	private static void Postfix(TMP_Text __instance) => TextGuard.Run(() => TextSkinner.Rematerial(__instance));
}
