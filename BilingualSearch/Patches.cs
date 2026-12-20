using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Mafi.Core.Entities;
using Mafi.Core.Products;
using Mafi.Core.UnlockingTree;
using Mafi.Localization;
using Mafi.Unity.Ui.Hud;
using Mafi.Unity.Ui.Hud.Toolbar.MenuItems;
using Mafi.Unity.Ui.Hud.Search;
using Mafi.Unity.Ui.Library;

namespace BilingualSearch;

class Patches
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static string JoinBilingualStrings(string str1, string str2) => str1 + " " + str2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static string CreateBilingualSearchString(ref LocStr str)
    {
        // LocStr is a struct and TranslatedString is now an instance property getter,
        // so the original call receives the struct by address (managed pointer).
        return JoinBilingualStrings(str.TranslatedString, LocalizationManager.GetUsEnStringFor(str));
    }

    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch]
    public class Patch_TranslatedString
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var innerType in AccessTools.InnerTypes(typeof(GlobalSearchTask)))
            {
                Utils.Log($"GlobalSearchTask.{innerType.Name} : {innerType}");
            }

            List<MethodBase> lst =
            [
                AccessTools.Method(typeof(ProtoPickerPopup<ProductProto>), "matches"),
                AccessTools.Method(typeof(ProtoUnlock), "MatchesSearchQuery"),
                AccessTools.Method(AccessTools.TypeByName("Mafi.Unity.Ui.Research.ResearchWindow+ResearchNodeUi"), "Matches"),
                AccessTools.Method(typeof(GlobalSearchTask), "search").GetAsyncMethod(),
            ];
            foreach (var method in lst)
            {
                Utils.Log("Altering a method: " + method);
            }

            return lst;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codeMatcher = new CodeMatcher(instructions, generator);

            var translatedStringGetter = AccessTools.PropertyGetter(typeof(LocStr), nameof(LocStr.TranslatedString));
            codeMatcher.MatchStartForward(
                    CodeMatch.Calls(translatedStringGetter)
                )
                .ThrowIfInvalid("Could not find call to " + nameof(LocStr.TranslatedString))
                .RemoveInstruction()
                .InsertAndAdvance(
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patches), nameof(CreateBilingualSearchString)))
                );
            return codeMatcher.Instructions();
        }
    }

    /// <summary>
    /// The toolbar search box (filters buildings, transports, etc. to build) matches the query against
    /// <c>ToolbarMenuItem.Name.Value</c> in a compiler-generated lambda of <c>ToolbarHud.updateSearch</c>.
    /// Append the US English name of the item's prototype to that string.
    /// </summary>
    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch]
    public class Patch_ToolbarSearch
    {
        // The lambda's name carries a compiler-assigned index (e.g. b__73_0), so find it by shape instead.
        static MethodBase TargetMethod()
        {
            foreach (var nested in AccessTools.InnerTypes(typeof(ToolbarHud)))
            {
                foreach (var method in AccessTools.GetDeclaredMethods(nested))
                {
                    if (!method.Name.StartsWith("<updateSearch>b__") || method.ReturnType != typeof(string)) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != 1 || parameters[0].ParameterType != typeof(ToolbarMenuItem)) continue;
                    Utils.Log("Altering a method: " + method);
                    return method;
                }
            }

            // Returning null makes Harmony throw, which is caught and logged in RegisterPrototypes.
            return null;
        }

        // The parameter must be named like the lambda's own parameter ("i"): Harmony binds it by name.
        static void Postfix(ToolbarMenuItem i, ref string __result)
        {
            // Items without a prototype (e.g. controllers) have no English name to add.
            if (!i.Proto.HasValue) return;

            // Transports (pipes, belts) build their name at runtime from the translated text, so the game has
            // no English text for them, see EnglishNames.
            var english = EnglishNames.Resolve(__result, LocalizationManager.GetUsEnStringFor(i.Proto.Value.Strings.Name));
            __result = JoinBilingualStrings(__result, english);
        }
    }

    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch(typeof(GlobalSearchTask), "nameOrProtoMatch")]
    public class GlobalSearchTask_nameOrProtoMatch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codeMatcher = new CodeMatcher(instructions, generator);

            var DefaultTitleGetter = AccessTools.PropertyGetter(typeof(IObjectWithTitle), nameof(IObjectWithTitle.DefaultTitle));
            codeMatcher.MatchStartForward(
                    CodeMatch.Calls(DefaultTitleGetter)
                )
                .ThrowIfInvalid("Could not find call to " + DefaultTitleGetter)
                .RemoveInstruction()
                .InsertAndAdvance(
                    CodeInstruction.Call((IObjectWithTitle objectWithTitle) => GetBilingualDefaultTitle(objectWithTitle))
                );

            return codeMatcher.Instructions();
        }

        static LocStrFormatted GetBilingualDefaultTitle(IObjectWithTitle objectWithTitle)
        {
            if (objectWithTitle is IEntity entity)
            {
                var bilingualDefaultTitle = JoinBilingualStrings(entity.DefaultTitle.Value, LocalizationManager.GetUsEnStringFor(entity.Prototype.Strings.Name));
                return new LocStrFormatted(bilingualDefaultTitle);
            }

            return objectWithTitle.DefaultTitle;
        }
    }
}