// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>
/// One pack is worth a whole magazine.
/// </summary>
[HarmonyPatch(typeof(CompAmmoUser), nameof(CompAmmoUser.CurAmmoCount), MethodType.Getter)]
public static class Patch_CompAmmoUser_CurAmmoCount
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnCurAmmoCount(CompAmmoUser __instance, ref int __result)
	{
		if (LaserChargePacks.UsesPacks(__instance))
		{
			__result = Math.Max(1, __instance.MagSize);
		}
	}
}
