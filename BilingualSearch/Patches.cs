using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Mafi;
using Mafi.Core;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Vehicles.Trucks;
using Mafi.Numerics;
using Mafi.Unity.InputControl;
using Mafi.Unity.InputControl.Factory;
using Mafi.Unity.Ui.Controllers.LayoutEntityPlacing;
using UnityEngine;

namespace BilingualSearch;

[HarmonyPatchCategory(BilingualSearch.HARMONY_PATCH_CATEGORY)]
[HarmonyPatch(typeof(Truck), "DoJob")]
public class Patch_Truck_DoJob
{
    static void Prefix()
    {
        try
        {
            Log.Info("I, the Truck, am doing my job");
        }
        catch (Exception e)
        {
            Log.Exception(e, "BilingualSearch Patches:Truck.DoJob:Prefix failed");
        }
    }
}