using System;
using System.Linq;
using System.Reflection;

namespace ForgemasterCrest;

/// <summary>
/// The Crest Wheel mod only shows the crests on its own list, and won't open at all while Hornet
/// wears any other. From version 1.1.4 it lets other mods add a crest to that list, so this adds
/// the Forgemaster crest. Older versions can't take it: with them, the wheel opens only while
/// Hornet wears one of the game's crests, and this crest isn't on it.
/// </summary>
internal static class CrestWheelCompat
{
    /// <summary>Crest Wheel's plugin id, which this plugin loads after, if it's there.</summary>
    internal const string PluginId = "moriko.silksong.crestwheel";

    internal static void Register()
    {
        Type? wheel = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "CrestWheel")
            ?.GetType("CrestWheel.CrestWheelPlugin", throwOnError: false);
        if (wheel == null)
            return;

        MethodInfo? register = wheel.GetMethod(
            "RegisterCrest", BindingFlags.Public | BindingFlags.Static, null, [typeof(string)], null);
        if (register == null)
        {
            ForgemasterCrestPlugin.Log.LogInfo(
                "This version of Crest Wheel can't show other mods' crests. Version 1.1.4 or later can.");
            return;
        }

        Guarded.Run(() => register.Invoke(null, [ForgemasterCrestPlugin.CrestName]),
            "adding the crest to Crest Wheel");
    }
}
