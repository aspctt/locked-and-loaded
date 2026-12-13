// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// A smelting bill's work depends on what is being melted. The game asks with the first
/// ingredient.
/// </summary>
[HarmonyPatch(typeof(RecipeDef), nameof(RecipeDef.WorkAmountTotal))]
public static class Patch_RecipeDef_WorkAmountTotal
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnWorkAmount(RecipeDef __instance, Thing thing, ref float __result)
	{
		float? work = AmmoSmelting.WorkFor(__instance, thing);
		if (work.HasValue)
		{
			__result = work.Value;
		}
	}
}
