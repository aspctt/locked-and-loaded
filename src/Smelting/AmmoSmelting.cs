// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Bills that break ammo and single-use launchers back down into materials. A bill takes
/// one crafting batch of a single thing and gives back half of each ingredient of that
/// thing's own make recipe. The recipes are in Defs/RecipeDefs/Ammo_smelting.xml, this
/// pass works out what each one accepts.
/// </summary>
public static class AmmoSmelting
{
	//// Types
	
	private class SmeltReturn
	{
		public int batch;
		public float work;
		public List<ThingDefCountClass> products = new();
	}
	
	//// Constants
	
	// Share of each make recipe ingredient that comes back, rounded down
	public const float RETURN_FRACTION = 0.5f;
	
	// Smelting work, relative to the make recipe's work
	public const float WORK_FRACTION = 0.25f;
	
	private const string GRENADE_CATEGORY_DEF_NAME = "Grenades";
	
	//// References and State
	
	private static readonly Dictionary<ThingDef, SmeltReturn> returnsByDef = new();
	
	private static bool hasApplied;
	
	//// Private Functions
	
	private static bool IsSingleUseLauncher(ThingDef def, ThingCategoryDef grenadeCategory)
	{
		if (def is AmmoDef || !def.IsWeapon || def.techLevel < TechLevel.Industrial || def.Verbs.NullOrEmpty())
		{
			return false;
		}
		if (grenadeCategory != null && def.thingCategories != null && def.thingCategories.Contains(grenadeCategory))
		{
			return false;
		}
		
		Type verbClass = def.Verbs[0].verbClass;
		return verbClass != null && typeof(Verb_ShootCEOneUse).IsAssignableFrom(verbClass);
	}
	
	/// <summary>
	/// The make recipe of every thing that can be smelted. Where a thing has several, the
	/// smallest batch is the one a bill works in.
	/// </summary>
	private static Dictionary<ThingDef, RecipeDef> CollectMakeRecipes()
	{
		Dictionary<ThingDef, RecipeDef> makeRecipes = new();
		ThingCategoryDef grenadeCategory = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(GRENADE_CATEGORY_DEF_NAME);
		List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
		for (int i = 0; i < recipes.Count; i++)
		{
			RecipeDef recipe = recipes[i];
			if (recipe.specialProducts != null || recipe.products == null || recipe.products.Count != 1 || recipe.products[0].count < 1)
			{
				continue;
			}
			ThingDef product = recipe.products[0].thingDef;
			if (!AmmoRecipes.IsAmmoRecipe(recipe, out _) && !IsSingleUseLauncher(product, grenadeCategory))
			{
				continue;
			}
			if (makeRecipes.TryGetValue(product, out RecipeDef? known) && known.products[0].count <= recipe.products[0].count)
			{
				continue;
			}
			makeRecipes[product] = recipe;
		}
		return makeRecipes;
	}
	
	/// <summary>Null when nothing would come back.</summary>
	private static SmeltReturn? ReturnFor(RecipeDef makeRecipe)
	{
		SmeltReturn smeltReturn = new()
		{
			batch = makeRecipe.products[0].count,
			work = makeRecipe.workAmount * WORK_FRACTION,
		};
		for (int i = 0; i < makeRecipe.ingredients.Count; i++)
		{
			// An ingredient that accepts several things has no single thing to give back
			IngredientCount ingredient = makeRecipe.ingredients[i];
			if (!ingredient.IsFixedIngredient)
			{
				continue;
			}
			ThingDef def = ingredient.FixedIngredient;
			int count = (int)Math.Floor(ingredient.CountRequiredOfFor(def, makeRecipe) * RETURN_FRACTION);
			if (count > 0)
			{
				smeltReturn.products.Add(new ThingDefCountClass(def, count));
			}
		}
		return smeltReturn.products.Count > 0 ? smeltReturn : null;
	}
	
	private static bool IsInAnyCategory(ThingDef def, List<ThingCategoryDef> categories)
	{
		if (def.thingCategories == null)
		{
			return false;
		}
		for (int i = 0; i < def.thingCategories.Count; i++)
		{
			for (ThingCategoryDef category = def.thingCategories[i]; category != null; category = category.parent)
			{
				if (categories.Contains(category))
				{
					return true;
				}
			}
		}
		return false;
	}
	
	private static bool Accepts(SmeltingExtension extension, ThingDef def, bool isCategorized)
	{
		if (!(def is AmmoDef))
		{
			return extension.singleUseLaunchers;
		}
		if (extension.singleUseLaunchers)
		{
			return false;
		}
		if (isCategorized)
		{
			return IsInAnyCategory(def, extension.ammoCategories);
		}
		return extension.otherAmmoMass.Includes(def.BaseMass);
	}
	
	private static void FillFilters(RecipeDef recipe, SmeltingExtension extension, List<ThingCategoryDef> claimedCategories)
	{
		// One ingredient that takes a batch of anything the bill accepts
		IngredientCount ingredient = new();
		ingredient.SetBaseCount(1f);
		recipe.ingredients.Clear();
		recipe.ingredients.Add(ingredient);
		recipe.fixedIngredientFilter = new ThingFilter();
		
		foreach (ThingDef def in returnsByDef.Keys)
		{
			if (!Accepts(extension, def, IsInAnyCategory(def, claimedCategories)))
			{
				continue;
			}
			ingredient.filter.SetAllow(def, true);
			recipe.fixedIngredientFilter.SetAllow(def, true);
		}
		
		// New bills start with nothing ticked, so nobody melts their stockpile by placing a bill
		recipe.defaultIngredientFilter = new ThingFilter();
	}
	
	//// Public API
	
	public static int BatchOf(ThingDef def)
	{
		return returnsByDef.TryGetValue(def, out SmeltReturn? smeltReturn) ? smeltReturn.batch : 1;
	}
	
	/// <summary>Half of the make recipe's ingredients for everything that went into a smelting bill.</summary>
	public static IEnumerable<Thing> ProductsFor(List<Thing> ingredients)
	{
		// Add up the stacks, a batch can arrive in several
		Dictionary<ThingDef, int> counts = new();
		for (int i = 0; i < ingredients.Count; i++)
		{
			counts.TryGetValue(ingredients[i].def, out int count);
			counts[ingredients[i].def] = count + ingredients[i].stackCount;
		}
		
		foreach (KeyValuePair<ThingDef, int> pair in counts)
		{
			if (!returnsByDef.TryGetValue(pair.Key, out SmeltReturn? smeltReturn))
			{
				continue;
			}
			for (int i = 0; i < smeltReturn.products.Count; i++)
			{
				// Split what comes back into whole stacks
				ThingDefCountClass product = smeltReturn.products[i];
				int remaining = (int)((long)product.count * pair.Value / smeltReturn.batch);
				while (remaining > 0)
				{
					Thing thing = ThingMaker.MakeThing(product.thingDef);
					thing.stackCount = Math.Min(remaining, product.thingDef.stackLimit);
					remaining -= thing.stackCount;
					yield return thing;
				}
			}
		}
	}
	
	/// <summary>Null for anything that is not being smelted.</summary>
	public static float? WorkFor(RecipeDef recipe, Thing? ingredient)
	{
		if (ingredient == null || !recipe.HasModExtension<SmeltingExtension>())
		{
			return null;
		}
		if (!returnsByDef.TryGetValue(ingredient.def, out SmeltReturn? smeltReturn))
		{
			return null;
		}
		
		return smeltReturn.work;
	}
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Work out what each thing gives back
		foreach (KeyValuePair<ThingDef, RecipeDef> pair in CollectMakeRecipes())
		{
			SmeltReturn? smeltReturn = ReturnFor(pair.Value);
			if (smeltReturn != null)
			{
				returnsByDef.Add(pair.Key, smeltReturn);
			}
		}
		
		// Collect the categories the bills claim between them
		List<RecipeDef> smeltingRecipes = new();
		List<ThingCategoryDef> claimedCategories = new();
		List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
		for (int i = 0; i < recipes.Count; i++)
		{
			SmeltingExtension extension = recipes[i].GetModExtension<SmeltingExtension>();
			if (extension == null)
			{
				continue;
			}
			smeltingRecipes.Add(recipes[i]);
			claimedCategories.AddRange(extension.ammoCategories);
		}
		
		// Fill each bill's filters
		for (int i = 0; i < smeltingRecipes.Count; i++)
		{
			FillFilters(smeltingRecipes[i], smeltingRecipes[i].GetModExtension<SmeltingExtension>(), claimedCategories);
		}
		
		Log.Message("[Locked & Loaded] Set up " + smeltingRecipes.Count + " smelting bills for " + returnsByDef.Count + " kinds of ammo and launchers.");
	}
}
