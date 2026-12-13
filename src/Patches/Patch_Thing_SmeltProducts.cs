// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using CombatExtended;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// CE gives back the loaded ammo of a smelted weapon, one item per shot. For a laser
/// weapon that is the pack of a full magazine, or nothing.
/// </summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.SmeltProducts))]
[HarmonyPriority(Priority.Last)]
public static class Patch_Thing_SmeltProducts
{
	//// Private Functions
	
	private static IEnumerable<Thing> WithLoadedPack(IEnumerable<Thing> products, bool isFull)
	{
		foreach (Thing product in products)
		{
			if (!LaserChargePacks.IsPack(product.def))
			{
				yield return product;
				continue;
			}
			if (isFull)
			{
				product.stackCount = 1;
				yield return product;
			}
		}
	}
	
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnSmeltProducts(Thing __instance, ref IEnumerable<Thing> __result)
	{
		CompAmmoUser ammoUser = __instance.TryGetComp<CompAmmoUser>();
		if (ammoUser == null || !LaserChargePacks.UsesPacks(ammoUser))
		{
			return;
		}
		
		__result = WithLoadedPack(__result, ammoUser.CurMagCount >= ammoUser.MagSize);
	}
}
