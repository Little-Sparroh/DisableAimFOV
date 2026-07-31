using System;
using System.Reflection;
using HarmonyLib;
using Pigeon.Math;
using Pigeon.Movement;
using UnityEngine;

[HarmonyPatch]
public static class AimFOVPatches
{
    private static MethodInfo defaultFOVGetter;
    private static FieldInfo isAimingPLField;
    private static FieldInfo fovField;
    private static FieldInfo aimFOVPLField;
    private static FieldInfo aimDurationPLField;
    private static FieldInfo aimStateChangeTimeField;

    internal static void Initialize()
    {
        defaultFOVGetter = AccessTools.PropertyGetter(typeof(PlayerLook), "DefaultFOV");
        isAimingPLField = AccessTools.Field(typeof(PlayerLook), "isAiming");
        fovField = AccessTools.Field(typeof(PlayerLook), "_fov");
        aimFOVPLField = AccessTools.Field(typeof(PlayerLook), "aimFOV");
        aimDurationPLField = AccessTools.Field(typeof(PlayerLook), "aimDuration");
        aimStateChangeTimeField = AccessTools.Field(typeof(PlayerLook), "aimStateChangeTime");
    }

    [HarmonyPatch(typeof(PlayerLook), "UpdateAiming")]
    [HarmonyPrefix]
    public static bool UpdateAimingPrefix(PlayerLook __instance)
    {
        try
        {
            if (!ConfigManager.EnableAimFOV.Value && isAimingPLField != null &&
                aimStateChangeTimeField != null && aimDurationPLField != null &&
                aimFOVPLField != null && defaultFOVGetter != null &&
                fovField != null)
            {
                var isAiming = (bool)isAimingPLField.GetValue(__instance);
                if (isAiming)
                {
                    var aimStateChangeTime = (float)aimStateChangeTimeField.GetValue(__instance);
                    aimStateChangeTime =
                        Mathf.Min(
                            aimStateChangeTime + Time.deltaTime /
                            (float)aimDurationPLField.GetValue(__instance), 1f);
                    aimStateChangeTimeField.SetValue(__instance, aimStateChangeTime);
                    var defaultFOV = (float)defaultFOVGetter.Invoke(__instance, null);
                    aimFOVPLField.SetValue(__instance, defaultFOV);
                    fovField.SetValue(__instance,
                        Mathf.LerpUnclamped(defaultFOV, defaultFOV, EaseFunctions.EaseInOutCubic(aimStateChangeTime)));
                }
                else if ((float)aimStateChangeTimeField.GetValue(__instance) > 0f)
                {
                    var aimStateChangeTime = (float)aimStateChangeTimeField.GetValue(__instance);
                    aimStateChangeTime =
                        Mathf.Max(
                            aimStateChangeTime - Time.deltaTime /
                            (float)aimDurationPLField.GetValue(__instance), 0f);
                    aimStateChangeTimeField.SetValue(__instance, aimStateChangeTime);
                    var defaultFOV = (float)defaultFOVGetter.Invoke(__instance, null);
                    aimFOVPLField.SetValue(__instance, defaultFOV);
                    fovField.SetValue(__instance,
                        Mathf.LerpUnclamped(defaultFOV, defaultFOV, EaseFunctions.EaseInOutCubic(aimStateChangeTime)));
                }

                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            StaticFOVPlugin.Logger.LogError($"Error in UpdateAimingPrefix: {ex.Message}");
            return true;
        }
    }

    [HarmonyPatch(typeof(PlayerLook), "UpdateCameraFOV")]
    [HarmonyPostfix]
    public static void UpdateCameraFOVPostfix(PlayerLook __instance)
    {
        try
        {
            if (!ConfigManager.EnableAimFOV.Value && isAimingPLField != null &&
                fovField != null && defaultFOVGetter != null)
            {
                var isAimingObj = isAimingPLField.GetValue(__instance);
                if (isAimingObj is bool isAiming && isAiming)
                    fovField.SetValue(__instance,
                        defaultFOVGetter.Invoke(__instance, null));
            }
        }
        catch (Exception ex)
        {
            StaticFOVPlugin.Logger.LogError($"Error in UpdateCameraFOVPostfix: {ex.Message}");
        }
    }
}