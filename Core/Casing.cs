using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UIRestyle.Core;

// Keep leaves the capitals but still writes abbreviations properly; Untouched changes nothing
public enum CaseMode { Keep, Title, Sentence, Untouched }

// The game's title font only has capitals, so the text behind it is cased every which way.
public static class Casing {
	private static readonly Regex Tag = new("(<[^<>]*>)");
	// BAD is also a word, so it only counts in capitals
	private static readonly Regex Abbreviation = new(
		@"(?<![\p{L}\p{Nd}.])(?:(?i:MOAB|BFB|ZOMG|DDT)|BAD)(?<plural>[sS])?(?![\p{L}\p{Nd}])(?<stop>\.)?");
	// the other abbreviations are written whole, in capitals
	private static readonly Regex Whole = new(@"(?<![\p{L}\p{Nd}.])(?i:CHIMPS|XP|HP|DPS)(?![\p{L}\p{Nd}])");
	// a dotted abbreviation is one token, so its letters are never recased
	private static readonly Regex Token = new(@"(?<dotted>(?:\p{Lu}\.){2,}s?)|[\p{L}\p{Nd}]+(?:['’]\p{L}+)*");

	private static readonly HashSet<string> Minor = new(StringComparer.OrdinalIgnoreCase) {
		"a", "an", "and", "as", "at", "but", "by", "for", "in", "of", "on", "or", "the", "to", "vs"
	};
	private static readonly HashSet<string> AsWritten = new() {
		"I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "TD", "BTD6", "CHIMPS", "XP", "HP", "DPS"
	};

	public static string Apply(string text, CaseMode mode) {
		if (string.IsNullOrEmpty(text) || mode == CaseMode.Untouched) { return text; }
		// decisions about the whole string are made on what the player sees, before anything changes
		string plain = Tag.Replace(text, "").Trim();
		if (mode == CaseMode.Title && IsSentence(plain)) { mode = CaseMode.Sentence; }
		if (mode == CaseMode.Sentence && plain.Any(char.IsLower)) { mode = CaseMode.Keep; }

		string[] parts = Tag.Split(text);
		for (int i = 0; i < parts.Length; i += 2) { parts[i] = Whole.Replace(Abbreviation.Replace(parts[i], Dot), m => m.Value.ToUpperInvariant()); }
		if (mode == CaseMode.Keep) { return string.Concat(parts); }

		int count = 0;
		for (int i = 0; i < parts.Length; i += 2) { count += Token.Matches(parts[i]).Count; }
		int index = 0;
		bool sentenceStart = true;
		for (int i = 0; i < parts.Length; i += 2) {
			parts[i] = Recase(parts[i], mode, count, ref index, ref sentenceStart);
		}
		return string.Concat(parts);
	}

	private static bool IsSentence(string plain) =>
		plain.Length > 0 && ".!?".Contains(plain[^1]) && plain.Split((char[]?) null, StringSplitOptions.RemoveEmptyEntries).Length > 5;

	private static string Dot(Match match) {
		string plural = match.Groups["plural"].Value, stop = match.Groups["stop"].Value;
		string letters = match.Value[..(match.Length - plural.Length - stop.Length)];
		string dotted = string.Concat(letters.Select(c => char.ToUpperInvariant(c) + "."));
		// the last dot doubles as the full stop
		return plural.Length == 0 ? dotted : dotted + "s" + stop;
	}

	private static string Recase(string text, CaseMode mode, int count, ref int index, ref bool sentenceStart) {
		var result = new StringBuilder();
		int copied = 0;
		foreach (Match match in Token.Matches(text)) {
			string gap = text[copied..match.Index];
			result.Append(gap);
			copied = match.Index + match.Length;
			if (Regex.IsMatch(gap, @"[.!?]\s")) { sentenceStart = true; }

			string word = match.Value;
			bool hyphenated = gap.EndsWith('-') || (copied < text.Length && text[copied] == '-');
			bool uniform = word == word.ToUpperInvariant() || word == word.ToLowerInvariant();
			if (!match.Groups["dotted"].Success && !AsWritten.Contains(word) && uniform) {
				string lower = word.ToLowerInvariant();
				bool capital = mode == CaseMode.Sentence ? sentenceStart
					: index == 0 || index == count - 1 || hyphenated || !Minor.Contains(lower);
				word = capital ? char.ToUpperInvariant(lower[0]) + lower[1..] : lower;
			}
			result.Append(word);
			index++;
			sentenceStart = false;
		}
		result.Append(text[copied..]);
		return result.ToString();
	}
}
