// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>Shortens the aiming time of a shooter who wears a quiver.</summary>
[HarmonyPatch(typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.WarmupTime), MethodType.Getter)]
public static class Patch_Verb_LaunchProjectileCE_WarmupTime
{
	//// Event Wiring
	
	[HarmonyPrepare]
	public static bool Prepare()
	{
		return QuiverAiming.IsQuiverModActive;
	}
	
	[HarmonyPostfix]
	public static void OnWarmupTime(Verb_LaunchProjectileCE __instance, ref float __result)
	{
		if (!QuiverAiming.ShortensWarmup(__instance))
		{
			return;
		}
		
		__result *= QuiverAiming.WARMUP_FACTOR;
	}
}
