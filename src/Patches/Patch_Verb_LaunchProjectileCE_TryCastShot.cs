// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>Bends a flamethrower's stream for the length of one shot.</summary>
[HarmonyPatch(typeof(Verb_LaunchProjectileCE), nameof(Verb_LaunchProjectileCE.TryCastShot))]
public static class Patch_Verb_LaunchProjectileCE_TryCastShot
{
	//// Event Wiring
	
	[HarmonyPrefix]
	public static void OnCastingShot(Verb_LaunchProjectileCE __instance, out FlamethrowerStreams.GravityOverride __state)
	{
		__state = FlamethrowerStreams.BendStream(__instance);
	}
	
	/// <summary>A finalizer and not a postfix, so the def gets its own gravity back when the shot throws.</summary>
	[HarmonyFinalizer]
	public static void OnShotCast(FlamethrowerStreams.GravityOverride __state)
	{
		FlamethrowerStreams.Restore(__state);
	}
}
