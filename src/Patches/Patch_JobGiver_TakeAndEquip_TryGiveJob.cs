// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using CombatExtended;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace LockedAndLoaded.Patches;

/// <summary>
/// AI pawns that go for ammo stop at a few packs in total.
/// </summary>
[HarmonyPatch(typeof(JobGiver_TakeAndEquip), nameof(JobGiver_TakeAndEquip.TryGiveJob))]
public static class Patch_JobGiver_TakeAndEquip_TryGiveJob
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnJobGiven(Pawn pawn, ref Job? __result)
	{
		if (__result == null || __result.def != JobDefOf.TakeInventory)
		{
			return;
		}
		Thing target = __result.targetA.Thing;
		if (target == null || !LaserChargePacks.IsPack(target.def))
		{
			return;
		}
		
		int wanted = LaserChargePacks.CARRIED_PACKS_LIMIT - LaserChargePacks.CarriedPacks(pawn);
		if (wanted <= 0)
		{
			__result = null;
			return;
		}
		__result.count = Math.Min(__result.count, wanted);
	}
}
