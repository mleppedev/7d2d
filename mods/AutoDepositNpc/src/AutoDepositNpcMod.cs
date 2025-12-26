using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed class AutoDepositNpcMod : IModApi
{
    public void InitMod(Mod modInstance)
    {
        AutoDepositNpc.Settings.Init(modInstance);

        var harmony = new Harmony("local.autodepositnpc");
        harmony.PatchAll(Assembly.GetExecutingAssembly());

        Debug.Log("[AutoDepositNpc] Initialized");
    }
}
