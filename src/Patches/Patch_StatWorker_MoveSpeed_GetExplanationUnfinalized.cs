// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Explains in the move speed breakdown why an Unconstrained pawn's final modifier ignores
/// its carried weight. Combat Extended's own lines above it still show the raw weight
/// factor, which is what the pawn would get without the gene.
/// </summary>
[HarmonyPatch(typeof(StatWorker_MoveSpeed), nameof(StatWorker_MoveSpeed.GetExplanationUnfinalized))]
public static class Patch_StatWorker_MoveSpeed_GetExplanationUnfinalized
{
	//// References and State
	
	// The worker also explains melee dodge, which keeps its weight penalty. Which stat it
	// serves sits in a protected field.
	private static readonly AccessTools.FieldRef<StatWorker, StatDef> statOfWorker = AccessTools.FieldRefAccess<StatWorker, StatDef>("stat");
	
	//// Event Wiring
	
	[HarmonyPrepare]
	public static bool Prepare()
	{
		return UnconstrainedCarriedWeight.IsHussarModActive;
	}
	
	[HarmonyPostfix]
	public static void OnGetExplanationUnfinalized(StatWorker_MoveSpeed __instance, StatRequest req, ref string __result)
	{
		if (statOfWorker(__instance) != StatDefOf.MoveSpeed || !req.HasThing || !UnconstrainedCarriedWeight.IsUnconstrained(req.Thing))
		{
			return;
		}
		
		__result += UnconstrainedCarriedWeight.ExplanationLine + "\n";
	}
}
