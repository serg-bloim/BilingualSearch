using System;
using System.Reflection;
using HarmonyLib;

namespace BilingualSearch;

public static class MyExtensions
{
    public static MethodInfo GetAsyncMethod(this MethodInfo methodInfo)
    {
        var type = methodInfo.DeclaringType;
        var stateMachineType = AccessTools.FirstInner(type, t => t.Name.StartsWith($"<{methodInfo.Name}>d__"));
        if (stateMachineType == null)
            return null;
        return AccessTools.Method(stateMachineType, "MoveNext");
    }
}

public class Utils
{
    public static void Log(string message)
    {
        Mafi.Log.Info(message);
    }

    public static void Exception(Exception ex, string message)
    {
        Mafi.Log.Exception(ex, message);
    }
}