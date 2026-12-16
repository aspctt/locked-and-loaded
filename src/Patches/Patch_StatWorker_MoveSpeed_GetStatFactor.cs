// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Lifts the carried weight penalty from Unconstrained pawns. Only move speed reaches this
/// function, so melee dodge is untouched.
/// </summary>
[HarmonyPatch(typeof(StatWorker_MoveSpeed), "GetStatFactor")]
public static class Patch_StatWorker_MoveSpeed_GetStatFactor
{
	//// Event Wiring
	
	[HarmonyPrepare]
	public static bool Prepare()
	{
		return UnconstrainedCarriedWeight.IsHussarModActive;
	}
	
	[HarmonyPrefix]
	public static bool OnGetStatFactor(Thing thing, ref float __result)
	{
		if (!UnconstrainedCarriedWeight.IsUnconstrained(thing))
		{
			return true;
		}
		
		__result = UnconstrainedCarriedWeight.MoveSpeedFactorFor(thing);
		return false;
	}
}
