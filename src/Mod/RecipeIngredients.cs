// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Shared helpers for the startup passes that edit a recipe's ingredients after the defs are
/// loaded. Edits made this late skip the work RimWorld does while resolving references, so
/// these keep the recipe's filters and caches in step with its ingredient list.
/// </summary>
public static class RecipeIngredients
{
	//// References and State
	
	// Private in RimWorld, and built from the ingredient list the first time a bill asks for it
	private static readonly FieldInfo premultipliedSmallIngredientsField = AccessTools.Field(typeof(RecipeDef), "premultipliedSmallIngredients");
	
	//// Public API
	
	/// <summary>The ingredient that takes exactly this one thing, or null if there is none.</summary>
	public static IngredientCount? FindFixed(RecipeDef recipe, ThingDef def)
	{
		List<IngredientCount> ingredients = recipe.ingredients;
		for (int i = 0; i < ingredients.Count; i++)
		{
			IngredientCount ingredient = ingredients[i];
			if (ingredient.IsFixedIngredient && ingredient.FixedIngredient == def)
			{
				return ingredient;
			}
		}
		return null;
	}
	
	/// <summary>
	/// Adds an ingredient that takes only this thing. The recipe's own filters have to accept
	/// it too, or the bill's ingredient settings would leave it out and haulers would never
	/// bring it. Returns the new ingredient, for a caller that keeps adjusting it.
	/// </summary>
	public static IngredientCount AddFixed(RecipeDef recipe, ThingDef def, int count)
	{
		IngredientCount ingredient = new();
		ingredient.filter.SetAllow(def, true);
		ingredient.SetBaseCount(count);
		recipe.ingredients.Add(ingredient);
		recipe.fixedIngredientFilter?.SetAllow(def, true);
		recipe.defaultIngredientFilter?.SetAllow(def, true);
		return ingredient;
	}
	
	/// <summary>
	/// Drops what a recipe cached from its old ingredients. Call it after any change to them,
	/// or a bill could keep working from the old list.
	/// </summary>
	public static void ClearCache(RecipeDef recipe)
	{
		premultipliedSmallIngredientsField.SetValue(recipe, null);
	}
}
