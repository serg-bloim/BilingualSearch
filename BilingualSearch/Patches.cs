using System;
using System.Globalization;
using HarmonyLib;
using Mafi;
using Mafi.Core.Products;
using Mafi.Localization;
using Mafi.Unity.Ui.Library;

namespace BilingualSearch;

class Patches
{
    public static CultureInfo EN_US = CultureInfo.CreateSpecificCulture(LocalizationManager.EN_US_CULTURE_INFO_ID);
    
    [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
    [HarmonyPatch(typeof(ProtoPickerPopup<ProductProto>), "matches")]
    public class ProtoPickerPopup_matches
    {
        static bool Prefix(ProductProto proto, string[] query, out bool __result)
        {
            try
            {
                string lower = proto.Strings.Name.TranslatedString.ToLower(LocalizationManager.CurrentCultureInfo)
                               + LocalizationManager.GetUsEnStringFor(proto.Strings.Name).ToLower(EN_US);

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
}