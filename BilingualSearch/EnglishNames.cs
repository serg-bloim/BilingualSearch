using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using Mafi.Localization;

namespace BilingualSearch;

/// <summary>
/// Recovers the English name of prototypes whose name is built at runtime from an already translated string,
/// like transports (<c>text.AppendRomanNumeral(4)</c> gives "Труба IV"). For those the game has no English
/// text of its own: <see cref="LocalizationManager.GetUsEnStringFor"/> returns the translated text.
/// The base word ("Труба") is a registered string though, so it is looked up in the game's string table
/// by its translated text, and the roman numeral is appended back.
/// </summary>
static class EnglishNames
{
    private static readonly Regex TrailingRomanNumeral = new(@"^(?<base>.*\S)\s+(?<numeral>[IVXLCDM]+)$", RegexOptions.Compiled);

    private static readonly Type EntryType = AccessTools.Inner(typeof(LocalizationManager), "LocEntry");
    private static readonly FieldInfo EntriesField = AccessTools.Field(typeof(LocalizationManager), "s_entries");
    private static readonly FieldInfo CountField = AccessTools.Field(typeof(LocalizationManager), "s_entriesCount");
    private static readonly FieldInfo TextField = EntryType == null ? null : AccessTools.Field(EntryType, "Text");
    private static readonly FieldInfo EnUsField = EntryType == null ? null : AccessTools.Field(EntryType, "EnUs");

    private static Dictionary<string, string> s_englishByTranslated = new();
    private static int s_indexedCount;
    private static bool s_reportedMissingFields;

    /// <summary>
    /// English name for a prototype name. <paramref name="translated"/> is the name as shown in the game,
    /// <paramref name="registeredEnglish"/> is what <see cref="LocalizationManager.GetUsEnStringFor"/> returned.
    /// </summary>
    public static string Resolve(string translated, string registeredEnglish)
    {
        // The game knows the English text, nothing to recover.
        if (registeredEnglish != translated) return registeredEnglish;

        var match = TrailingRomanNumeral.Match(translated);
        if (!match.Success) return registeredEnglish;

        try
        {
            if (!TryGetEnglish(match.Groups["base"].Value, out var english)) return registeredEnglish;
            return english + " " + match.Groups["numeral"].Value;
        }
        catch (Exception e)
        {
            Utils.Exception(e, "Failed to resolve the English name of " + translated);
            return registeredEnglish;
        }
    }

    private static bool TryGetEnglish(string translatedBase, out string english)
    {
        refreshIndex();
        return s_englishByTranslated.TryGetValue(translatedBase, out english);
    }

    // Strings registered later (by mods) grow the table, so the index is extended when it has grown.
    private static void refreshIndex()
    {
        if (EntriesField == null || CountField == null || TextField == null || EnUsField == null)
        {
            if (!s_reportedMissingFields)
            {
                s_reportedMissingFields = true;
                Utils.Log("The game's string table was not found, English names of pipes and belts are unavailable");
            }

            return;
        }

        var count = (int)CountField.GetValue(null);
        if (count == s_indexedCount) return;

        var entries = (Array)EntriesField.GetValue(null);
        var index = new Dictionary<string, string>();
        for (var i = 0; i < count && i < entries.Length; i++)
        {
            var entry = entries.GetValue(i);
            if (entry == null) continue;
            var text = (string)TextField.GetValue(entry);
            var enUs = (string)EnUsField.GetValue(entry);
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(enUs)) continue;
            // Several strings can share a translation, the first registered one wins.
            if (!index.ContainsKey(text)) index[text] = enUs;
        }

        s_englishByTranslated = index;
        s_indexedCount = count;
        Utils.Log($"Indexed {index.Count} strings for English name lookup");
    }
}
