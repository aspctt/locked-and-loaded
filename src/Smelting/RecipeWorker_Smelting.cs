// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// The game divides the ingredient count by the value from
/// IngredientValueGetter_CraftingBatch and rounds up. Asking for a hair under one batch
/// keeps a float error from turning a batch of 250 into 251.
/// </summary>
public class RecipeWorker_Smelting : RecipeWorker
{
	//// Constants
	
	private const float ROUNDING_SLACK = 0.9999f;
	
	//// Event Wiring
	
	public override float GetIngredientCount(IngredientCount ingredient, Bill bill)
	{
		return ingredient.GetBaseCount() * ROUNDING_SLACK;
	}
}
