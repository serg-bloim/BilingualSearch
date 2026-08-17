using System;
using HarmonyLib;
using Mafi;
using Mafi.Collections;
using Mafi.Core.Console;
using Mafi.Core.Game;
using Mafi.Core.Mods;
using Mafi.Core.Prototypes;
using Mafi.Unity.InputControl;

namespace BilingualSearch;

public sealed class BilingualSearch : IMod
{
    public const string HARMONY_PATCH_CATEGORY = "BilingualSearch";
    private readonly Harmony harm = new("BilingualSearch");
    
    // Mod constructor will be called on mod loading.
    public BilingualSearch(ModManifest manifest) : base()
    {
        Manifest = manifest;
        JsonConfig = new ModJsonConfig(this);
    }


    public void RegisterPrototypes(ProtoRegistrator registrator)
    {
        Log.Info("BilingualSearch: applying patches");
        try
        {
            harm.UnpatchCategory(HARMONY_PATCH_CATEGORY);
            harm.PatchCategory(HARMONY_PATCH_CATEGORY);
            Log.Info("BilingualSearch: patching complete");
        }
        catch (Exception e)
        {
            Log.Exception(e, "BilingualSearch: failed to patch");
        }
    }

    public void RegisterDependencies(DependencyResolverBuilder depBuilder, ProtosDb protosDb, bool gameWasLoaded)
    {
    }

    public void EarlyInit(DependencyResolver resolver)
    {
        Log.Info($"BilingualSearch: v1");
    }

    public void Initialize(DependencyResolver resolver, bool gameWasLoaded)
    {
        Utils.console = resolver.Resolve<IGameConsole>();
    }

    public void MigrateJsonConfig(VersionSlim savedVersion, Dict<string, object> savedValues)
    {
    }

    public ModManifest Manifest { get; }
    public bool IsUiOnly { get; }
    public Option<IConfig> ModConfig { get; }
    public ModJsonConfig JsonConfig { get; }

    public void Dispose()
    {
    }
}

public class Utils
{
    public static IGameConsole console;

    public static void SetPrivateProperty(object obj, string propertyName, object upd)
    {
        Traverse.Create(obj).Field($"<{propertyName}>k__BackingField").SetValue(upd);
    }
}