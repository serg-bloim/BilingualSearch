using System;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using Mafi;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using Mafi.Core.Research;
using Mafi.Core.UnlockingTree;
using Mafi.Core.Utils;
using Mafi.Localization;
using Mafi.Unity.Ui.Library;

namespace BilingualSearch;

class Patches
{
    public static string CreateBilingualSearchString(LocStr str)
    {
        return str.TranslatedString.ToLower(LocalizationManager.CurrentCultureInfo)
               + LocalizationManager.GetUsEnStringFor(str).ToLower(EN_US);
    }

    private static CultureInfo EN_US = CultureInfo.CreateSpecificCulture(LocalizationManager.EN_US_CULTURE_INFO_ID);

    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch(typeof(ProtoPickerPopup<ProductProto>), "matches")]
    public class ProtoPickerPopup_matches
    {
        static bool Prefix(ProductProto proto, string[] query, out bool __result)
        {
            try
            {
                var locStr = proto.Strings.Name;
                string lower = CreateBilingualSearchString(locStr);

                foreach (string str in query)
                {
                    if (!lower.Contains(str))
                    {
                        __result = false;
                        return false;
                    }
                }

                __result = true;
                return false;
            }
            catch (Exception e)
            {
                Log.Exception(e, "BilingualSearch Patches:ProtoPickerPopup_matches:Prefix failed");
            }

            __result = false;
            return true;
        }
    }

    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch]
    public class ResearchNodeUi_Matches
    {
        public static MethodBase TargetMethod()
        {
            var method = AccessTools.Method(AccessTools.TypeByName("Mafi.Unity.Ui.Research.ResearchWindow+ResearchNodeUi"), "Matches");
            Log.Info($"Qwerty: {method}");
            return method;
        }

        static bool Prefix(object __instance, string[] query, ref bool __result)
        {
            try
            {
                var node = Traverse.Create(__instance).Property<ResearchNode>("Node").Value;
                if (UiSearchUtils.Matches(CreateBilingualSearchString(node.Proto.Strings.Name), query))
                {
                    __result = true;
                    return false;
                }

                foreach (IUnlockNodeUnit unit in node.Units)
                {
                    if (!unit.HideInUI && unit.MatchesSearchQuery(query))
                    {
                        __result = true;
                        return false;
                    }
                }

                __result = false;
                return false;
            }
            catch (Exception e)
            {
                Log.Exception(e, "BilingualSearch Patches:ResearchNodeUi_Matches:Prefix failed");
            }

            __result = false;
            return true;
        }
    }

    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch(typeof(ProtoUnlock), "MatchesSearchQuery")]
    public class ProtoUnlock_MatchesSearchQuery
    {
        static bool Prefix(ProtoUnlock __instance, string[] query, ref bool __result)
        {
            try
            {
                foreach (IProto unlockedProto in __instance.UnlockedProtos)
                {
                    if (UiSearchUtils.Matches(CreateBilingualSearchString(unlockedProto.Strings.Name), query))
                    {
                        __result = true;
                        return false;
                    }
                }

                __result = false;
                return false;
            }
            catch (Exception e)
            {
                Log.Exception(e, "BilingualSearch Patches:ProtoUnlock_MatchesSearchQuery:Prefix failed");
            }

            __result = false;
            return true;
        }
    }
}