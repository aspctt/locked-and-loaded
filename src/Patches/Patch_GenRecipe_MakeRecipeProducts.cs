// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>Hands out what a smelting bill gives back, after whatever the recipe makes itself.</summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
public static class Patch_GenRecipe_MakeRecipeProducts
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static IEnumerable<Thing> OnProductsMade(IEnumerable<Thing> __result, RecipeDef recipeDef, List<Thing> ingredients)
	{
		foreach (Thing product in __result)
		{
			yield return product;
		}
		if (!recipeDef.HasModExtension<SmeltingExtension>())
		{
			yield break;
		}
		foreach (Thing product in AmmoSmelting.ProductsFor(ingredients))
		{
			yield return product;
		}
	}
}
