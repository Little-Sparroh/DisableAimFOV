using System;
using System.Reflection;
using HarmonyLib;
using Pigeon.Movement;

[HarmonyPatch]
public static class AdditiveFOVPatches
{
    private static FieldInfo addFovField;
    private static FieldInfo fovField;
    private static FieldInfo enableMenuCameraField;

    internal static void Initialize()
    {
        addFovField = AccessTools.Field(typeof(PlayerLook), "addFOV");
        fovField = AccessTools.Field(typeof(PlayerLook), "_fov");
        enableMenuCameraField = AccessTools.Field(typeof(PlayerLook), "_enableMenuCamera");

        if (addFovField == null)
            StaticFOVPlugin.Logger.LogWarning(
                "PlayerLook.addFOV field not found — additive FOV blocking may be incomplete.");
    }


    [HarmonyPatch(typeof(PlayerLook), nameof(PlayerLook.AddFOV))]
    [HarmonyPrefix]
    public static bool AddFOVPrefix()
    {
        return ConfigManager.EnableAdditiveFOV == null || ConfigManager.EnableAdditiveFOV.Value;
    }


    [HarmonyPatch(typeof(PlayerLook), "UpdateCameraFOV")]
    [HarmonyPrefix]
    public static void UpdateCameraFOVPrefix(PlayerLook __instance)
    {
        try
        {
            if (ConfigManager.EnableAdditiveFOV != null && !ConfigManager.EnableAdditiveFOV.Value)
                addFovField?.SetValue(__instance, 0f);
        }
        catch (Exception ex)
        {
            StaticFOVPlugin.Logger.LogError($"Error in UpdateCameraFOVPrefix (additive): {ex.Message}");
        }
    }


    [HarmonyPatch(typeof(PlayerLook), "UpdateCameraFOV")]
    [HarmonyPostfix]
    public static void UpdateCameraFOVPostfix(PlayerLook __instance)
    {
        try
        {
            if (ConfigManager.EnableAdditiveFOV == null || ConfigManager.EnableAdditiveFOV.Value)
                return;

            if (fovField == null)
                return;

            var baseFov = (float)fovField.GetValue(__instance);
            if (__instance.Camera != null)
                __instance.Camera.fieldOfView = baseFov;

            var menuCam = enableMenuCameraField != null ? (int)enableMenuCameraField.GetValue(__instance) : 0;
            if (menuCam <= 0 && __instance.FirstPersonCamera != null)
                __instance.FirstPersonCamera.fieldOfView = baseFov;
        }
        catch (Exception ex)
        {
            StaticFOVPlugin.Logger.LogError($"Error in UpdateCameraFOVPostfix (additive): {ex.Message}");
        }
    }
}