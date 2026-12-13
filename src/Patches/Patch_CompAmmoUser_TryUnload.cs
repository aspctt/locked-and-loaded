// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// A full magazine gives its pack back through CE's own code. A partly used charge is
/// lost.
/// </summary>
[HarmonyPatch(typeof(CompAmmoUser), nameof(CompAmmoUser.TryUnload), new[] { typeof(Thing), typeof(bool) }, new[] { ArgumentType.Out, ArgumentType.Normal })]
public static class Patch_CompAmmoUser_TryUnload
{
	//// Event Wiring
	
	[HarmonyPrefix]
	public static bool OnUnloading(CompAmmoUser __instance, ref Thing? droppedAmmo, ref bool __result)
	{
		if (!LaserChargePacks.UsesPacks(__instance) || !__instance.UseAmmo || !__instance.HasMagazine || __instance.Holder == null)
		{
			return true;
		}
		int loaded = __instance.CurMagCount;
		if (loaded <= 0 || loaded >= __instance.MagSize)
		{
			return true;
		}
		
		droppedAmmo = null;
		__instance.CurMagCount = 0;
		__result = true;
		return false;
	}
}
