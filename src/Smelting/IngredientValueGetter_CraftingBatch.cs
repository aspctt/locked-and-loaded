// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Counts an ingredient in crafting batches, so a count of 1 asks for as many of a thing
/// as its own make recipe produces.
/// </summary>
public class IngredientValueGetter_CraftingBatch : IngredientValueGetter
{
	//// Event Wiring
	
	public override float ValuePerUnitOf(ThingDef def)
	{
		return 1f / AmmoSmelting.BatchOf(def);
	}
	
	public override string BillRequirementsDescription(RecipeDef recipe, IngredientCount ingredient)
	{
		return "LAL_SmeltingRequirement".Translate();
	}
	
	public override string ExtraDescriptionLine(RecipeDef recipe)
	{
		return "LAL_SmeltingReturn".Translate(AmmoSmelting.RETURN_FRACTION.ToStringPercent());
	}
}
