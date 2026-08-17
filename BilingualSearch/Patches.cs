using System;
using System.Globalization;
using HarmonyLib;
using Mafi;
using Mafi.Core.Products;
using Mafi.Localization;
using Mafi.Unity.Ui.Library;

namespace BilingualSearch;

class Data
{
    public static CultureInfo EN_US = CultureInfo.CreateSpecificCulture(LocalizationManager.EN_US_CULTURE_INFO_ID);
}
// [HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
// [HarmonyPatch(typeof(ProtoPickerPopup<ProductProto>), "search")]
// public class Patch_Truck_DoJob
// {
//     static void Prefix()
//     {
//         try
//         {
//
//             Utils.console.WriteLine("I, the Truck, am doing my job");
//         }
//         catch (Exception e)
//         {
//             Log.Exception(e, "TestMod Patches:Truck.DoJob:Prefix failed");
//         }
//     }
// }

[HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
[HarmonyPatch(typeof(ProtoPickerPopup<ProductProto>), "matches")]
public class ProtoPickerPopup_matches
{

    static bool Prefix(ProductProto proto, string[] query, out bool __result)
    {
        try
        {
            string lower = proto.Strings.Name.TranslatedString.ToLower(LocalizationManager.CurrentCultureInfo)
                            + LocalizationManager.GetUsEnStringFor(proto.Strings.Name).ToLower(Data.EN_US);

            var dbg_msg = proto.Strings.Name.Id + " / " + lower;
            foreach (string str in query)
            {
                if (!lower.Contains(str))
                {
                    __result = false;
                    Utils.console.WriteLine($"match = {__result} : {dbg_msg}");
                    return false;
                }
            }

            __result = true;
            Utils.console.WriteLine($"match = {__result} : {dbg_msg}");
            return false;
        }
        catch (Exception e)
        {
            Log.Exception(e, "TestMod Patches:Truck.DoJob:Prefix failed");
        }

        __result = false;
        return true;
    }
}