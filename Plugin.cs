using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
[MycoMod(null, ModFlags.IsClientSide)]
public class StaticFOVPlugin : BaseUnityPlugin
{
    public const string PluginGUID = "sparroh.staticfov";
    public const string PluginName = "StaticFOV";
    public const string PluginVersion = "1.2.1";

    internal new static ManualLogSource Logger;

    private Harmony harmony;

    private void Awake()
    {
        Logger = base.Logger;

        ConfigManager.Initialize(Config, Logger);

        try
        {
            AimFOVPatches.Initialize();
            AdditiveFOVPatches.Initialize();
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error setting up access tools: {ex.Message}");
        }

        try
        {
            harmony = new Harmony(PluginGUID);
            harmony.PatchAll(typeof(AimFOVPatches));
            harmony.PatchAll(typeof(AdditiveFOVPatches));
        }
        catch (Exception ex)
        {
            Logger.LogError($"Error applying patches: {ex.Message}");
        }

        Logger.LogInfo(
            $"{PluginName} v{PluginVersion} loaded. Aim FOV={ConfigManager.EnableAimFOV.Value}, Additive FOV={ConfigManager.EnableAdditiveFOV.Value}");
    }

    private void Update()
    {
        ConfigManager.Tick();
    }

    private void OnDestroy()
    {
        ConfigManager.Dispose();
        harmony?.UnpatchSelf();
    }
}