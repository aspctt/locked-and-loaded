// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.RegularExpressions;
using CombatExtended;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Rebalances every recipe that makes a Combat Extended ammo item: smaller batches, a
/// higher cost per round, more work for small calibers and a propellant ingredient. It
/// walks the DefDatabase, so calibers added by other mods are covered too. Neolithic and
/// medieval ammo and laser charge packs are left alone, they are balanced by hand
/// elsewhere, and so is anything marked HandTunedRecipe.
/// </summary>
public static class AmmoRecipes
{
	//// Constants
	
	// Batch size, relative to CE's
	public const double BATCH_FACTOR = 0.5;
	
	// Materials plus propellant per round by market value, relative to CE's materials per round
	public const double COST_FACTOR = 1.3;
	
	// Share of the new cost that is propellant
	public const double PROPELLANT_SHARE = 0.2;
	
	// Work per round, relative to CE's
	public const double SMALL_ARMS_WORK_FACTOR = 1.6;
	public const double HEAVY_CARTRIDGE_WORK_FACTOR = 1.3;
	public const double ORDNANCE_WORK_FACTOR = 1.0;
	
	// Mass per round that separates the three sizes, for ammo CE's own grouping does not cover
	public const float SMALL_ARMS_MASS_LIMIT = 0.09f;
	public const float HEAVY_CARTRIDGE_MASS_LIMIT = 0.2f;
	
	public const double WORK_ROUNDING = 10;
	
	private const string CHARGED_RESEARCH_DEF_NAME = "ChargedShot";
	private const string RAILGUN_AMMO_CLASS_DEF_NAME = "RailgunSabot";
	
	// CE groups its calibers by pointing each ammo set at a generic one. These are the generic sets
	// that decide the size of a caliber.
	private static readonly HashSet<string> SMALL_ARMS_SETS = new()
	{
		"AmmoSet_Pistol",
		"AmmoSet_PistolMagnum",
		"AmmoSet_Rifle",
		"AmmoSet_RifleIntermediate",
		"AmmoSet_RifleMagnum",
		"AmmoSet_Shotgun",
		"AmmoSet_RevolverShotgun",
	};
	
	private static readonly HashSet<string> HEAVY_CARTRIDGE_SETS = new()
	{
		"AmmoSet_AntiMateriel",
	};
	
	private static readonly HashSet<string> ORDNANCE_SETS = new()
	{
		"AmmoSet_Autocannon",
		"AmmoSet_LightCannon",
		"AmmoSet_HeavyCannon",
		"AmmoSet_ArtilleryShell",
		"AmmoSet_LauncherGrenade",
		"AmmoSet_81mmMortarShell",
	};
	
	private static readonly HashSet<string> ORDNANCE_CATEGORIES = new()
	{
		"AmmoGrenades",
		"AmmoShells",
		"AmmoRockets",
		"AmmoMissiles",
	};
	
	private static readonly Regex TRAILING_BATCH_PATTERN = new(@"\s+x\s?\d+\s*$", RegexOptions.IgnoreCase);
	
	//// References and State
	
	private static readonly FieldInfo premultipliedSmallIngredientsField = AccessTools.Field(typeof(RecipeDef), "premultipliedSmallIngredients");
	
	private static readonly Dictionary<AmmoDef, List<string>> sizeSetsByAmmo = new();
	
	private static ResearchProjectDef? chargedResearch;
	private static bool hasApplied;
	
	//// Private Functions
	
	private static int RoundHalfUp(double value)
	{
		return (int)Math.Floor(value + 0.5);
	}
	
	private static int RoundHalfDown(double value)
	{
		return (int)Math.Ceiling(value - 0.5);
	}
	
	/// <summary>
	/// Nearest 10 from 100 up, nearest 5 from 20 up, otherwise a whole number. A batch that
	/// falls right between two steps takes the smaller one, so 5 shells become 2.
	/// </summary>
	private static int TidyBatch(double value)
	{
		if (value >= 100)
		{
			return RoundHalfDown(value / 10) * 10;
		}
		if (value >= 20)
		{
			return RoundHalfDown(value / 5) * 5;
		}
		return Math.Max(1, RoundHalfDown(value));
	}
	
	private static bool IsRebalancedRecipe(RecipeDef recipe, [NotNullWhen(true)] out AmmoDef? ammo)
	{
		return IsAmmoRecipe(recipe, out ammo) && !recipe.HasModExtension<HandTunedRecipe>();
	}
	
	/// <summary>Maps each ammo to the generic sets its calibers point at.</summary>
	private static void CollectSizeSets()
	{
		sizeSetsByAmmo.Clear();
		List<AmmoSetDef> sets = DefDatabase<AmmoSetDef>.AllDefsListForReading;
		for (int i = 0; i < sets.Count; i++)
		{
			AmmoSetDef set = sets[i];
			if (set.ammoTypes == null)
			{
				continue;
			}
			string sizeSet = (set.similarTo ?? set).defName;
			for (int j = 0; j < set.ammoTypes.Count; j++)
			{
				AmmoDef ammo = set.ammoTypes[j].ammo;
				if (ammo == null)
				{
					continue;
				}
				if (!sizeSetsByAmmo.TryGetValue(ammo, out List<string>? sizeSets))
				{
					sizeSets = new List<string>();
					sizeSetsByAmmo.Add(ammo, sizeSets);
				}
				sizeSets.Add(sizeSet);
			}
		}
	}
	
	private static bool IsInOrdnanceCategory(AmmoDef ammo)
	{
		if (ammo.thingCategories == null)
		{
			return false;
		}
		for (int i = 0; i < ammo.thingCategories.Count; i++)
		{
			for (ThingCategoryDef category = ammo.thingCategories[i]; category != null; category = category.parent)
			{
				if (ORDNANCE_CATEGORIES.Contains(category.defName))
				{
					return true;
				}
			}
		}
		return false;
	}
	
	private static bool IsInAnySet(List<string> sizeSets, HashSet<string> wanted)
	{
		for (int i = 0; i < sizeSets.Count; i++)
		{
			if (wanted.Contains(sizeSets[i]))
			{
				return true;
			}
		}
		return false;
	}
	
	/// <summary>
	/// The biggest size an ammo belongs to wins, so a round shared with a launcher counts as
	/// ordnance.
	/// </summary>
	private static double WorkFactorFor(AmmoDef ammo)
	{
		if (IsInOrdnanceCategory(ammo))
		{
			return ORDNANCE_WORK_FACTOR;
		}
		
		// Use CE's own grouping where the caliber has one
		if (sizeSetsByAmmo.TryGetValue(ammo, out List<string>? sizeSets))
		{
			if (IsInAnySet(sizeSets, ORDNANCE_SETS))
			{
				return ORDNANCE_WORK_FACTOR;
			}
			if (IsInAnySet(sizeSets, HEAVY_CARTRIDGE_SETS))
			{
				return HEAVY_CARTRIDGE_WORK_FACTOR;
			}
			if (IsInAnySet(sizeSets, SMALL_ARMS_SETS))
			{
				return SMALL_ARMS_WORK_FACTOR;
			}
		}
		
		// Charged, mechanoid and ungrouped modded calibers go by weight
		float mass = ammo.BaseMass;
		if (mass < SMALL_ARMS_MASS_LIMIT)
		{
			return SMALL_ARMS_WORK_FACTOR;
		}
		return mass < HEAVY_CARTRIDGE_MASS_LIMIT ? HEAVY_CARTRIDGE_WORK_FACTOR : ORDNANCE_WORK_FACTOR;
	}
	
	/// <summary>Railguns throw their slug with magnets, so it is made without any propellant.</summary>
	private static bool NeedsPropellant(AmmoDef ammo)
	{
		return ammo.ammoClass == null || ammo.ammoClass.defName != RAILGUN_AMMO_CLASS_DEF_NAME;
	}
	
	private static bool IsChargedRecipe(RecipeDef recipe)
	{
		if (chargedResearch == null)
		{
			return false;
		}
		return recipe.researchPrerequisite == chargedResearch || (recipe.researchPrerequisites != null && recipe.researchPrerequisites.Contains(chargedResearch));
	}
	
	/// <summary>
	/// Market value of one unit of an ingredient's count. An ingredient that accepts several
	/// things is priced by the cheapest one.
	/// </summary>
	private static double UnitValue(RecipeDef recipe, IngredientCount ingredient)
	{
		double lowest = double.MaxValue;
		foreach (ThingDef def in ingredient.filter.AllowedThingDefs)
		{
			float valuePerUnit = recipe.IngredientValueGetter.ValuePerUnitOf(def);
			if (valuePerUnit <= 0f)
			{
				continue;
			}
			lowest = Math.Min(lowest, def.BaseMarketValue / valuePerUnit);
		}
		return lowest == double.MaxValue ? 0 : lowest;
	}
	
	private static IngredientCount? FindFixedIngredient(RecipeDef recipe, ThingDef def)
	{
		for (int i = 0; i < recipe.ingredients.Count; i++)
		{
			IngredientCount ingredient = recipe.ingredients[i];
			if (ingredient.IsFixedIngredient && ingredient.FixedIngredient == def)
			{
				return ingredient;
			}
		}
		return null;
	}
	
	private static void AddPropellant(RecipeDef recipe, ThingDef propellant, int count)
	{
		// CE's sabot rounds already use chemfuel, the propellant goes on top of it
		IngredientCount? existing = FindFixedIngredient(recipe, propellant);
		if (existing != null)
		{
			existing.SetBaseCount(existing.GetBaseCount() + count);
			return;
		}
		
		IngredientCount ingredient = new();
		ingredient.filter.SetAllow(propellant, true);
		ingredient.SetBaseCount(count);
		recipe.ingredients.Add(ingredient);
		recipe.fixedIngredientFilter?.SetAllow(propellant, true);
		recipe.defaultIngredientFilter?.SetAllow(propellant, true);
	}
	
	private static void UpdateTexts(RecipeDef recipe, AmmoDef ammo, int oldBatch, int newBatch)
	{
		// CE writes the batch at the end of the label, and not always the right one
		string label = TRAILING_BATCH_PATTERN.Replace(recipe.label ?? ammo.label, "");
		recipe.UpdateLabel(label + " x" + newBatch);
		
		// Keep the description when the old batch can be swapped out safely, so translations and
		// other mods' wording survive. Otherwise write a new one.
		string description = recipe.description ?? "";
		Regex oldBatchPattern = new(@"(?<![\w.])" + oldBatch + @"(?!\w|\.\d)");
		if (oldBatchPattern.Matches(description).Count == 1)
		{
			recipe.description = oldBatchPattern.Replace(description, newBatch.ToString());
			return;
		}
		recipe.description = "LAL_AmmoRecipeDescription".Translate(ammo.label, newBatch);
	}
	
	private static void Rebalance(RecipeDef recipe, AmmoDef ammo)
	{
		// Halve the batch, without going over one stack
		ThingDefCountClass product = recipe.products[0];
		int oldBatch = product.count;
		int newBatch = Math.Min(TidyBatch(oldBatch * BATCH_FACTOR), Math.Max(1, ammo.stackLimit));
		double batchRatio = (double)newBatch / oldBatch;
		
		// Scale CE's materials to their share of the new cost
		bool needsPropellant = NeedsPropellant(ammo);
		double materialShare = needsPropellant ? 1.0 - PROPELLANT_SHARE : 1.0;
		double oldCost = 0;
		double newCost = 0;
		for (int i = 0; i < recipe.ingredients.Count; i++)
		{
			IngredientCount ingredient = recipe.ingredients[i];
			double unitValue = UnitValue(recipe, ingredient);
			int count = Math.Max(1, RoundHalfUp(ingredient.GetBaseCount() * batchRatio * COST_FACTOR * materialShare));
			oldCost += ingredient.GetBaseCount() * unitValue;
			newCost += count * unitValue;
			ingredient.SetBaseCount(count);
		}
		
		// Fill the rest of the target cost with propellant
		if (needsPropellant)
		{
			ThingDef propellant = IsChargedRecipe(recipe) ? CE_ThingDefOf.FSX : ThingDefOf.Chemfuel;
			double targetCost = oldCost * batchRatio * COST_FACTOR;
			int propellantCount = Math.Max(1, RoundHalfUp((targetCost - newCost) / propellant.BaseMarketValue));
			AddPropellant(recipe, propellant, propellantCount);
		}
		
		// Scale the work with the batch and the caliber's size
		double work = recipe.workAmount * batchRatio * WorkFactorFor(ammo);
		recipe.workAmount = (float)Math.Max(WORK_ROUNDING, RoundHalfUp(work / WORK_ROUNDING) * WORK_ROUNDING);
		
		// Write the new batch and drop what the recipe cached from the old ingredients
		product.count = newBatch;
		UpdateTexts(recipe, ammo, oldBatch, newBatch);
		premultipliedSmallIngredientsField.SetValue(recipe, null);
	}
	
	//// Public API
	
	/// <summary>
	/// A recipe that makes modern ammo. Neolithic and medieval ammo and laser charge packs do
	/// not count, they have their own rules.
	/// </summary>
	public static bool IsAmmoRecipe(RecipeDef recipe, [NotNullWhen(true)] out AmmoDef? ammo)
	{
		ammo = null;
		if (recipe.specialProducts != null || recipe.products == null || recipe.products.Count != 1 || recipe.products[0].count < 1)
		{
			return false;
		}
		if (recipe.ingredients.NullOrEmpty() || recipe.workAmount <= 0f)
		{
			return false;
		}
		if (!AmmoStackLimits.IsAmmoItem(recipe.products[0].thingDef))
		{
			return false;
		}
		
		ammo = (AmmoDef)recipe.products[0].thingDef;
		if (ammo.techLevel != TechLevel.Undefined && ammo.techLevel <= TechLevel.Medieval)
		{
			return false;
		}
		return !LaserChargePacks.IsPack(ammo);
	}
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Look up what the rules refer to
		chargedResearch = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(CHARGED_RESEARCH_DEF_NAME);
		CollectSizeSets();
		
		// Rebalance every ammo recipe
		int changed = 0;
		List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
		for (int i = 0; i < recipes.Count; i++)
		{
			if (!IsRebalancedRecipe(recipes[i], out AmmoDef? ammo))
			{
				continue;
			}
			Rebalance(recipes[i], ammo);
			changed++;
		}
		
		sizeSetsByAmmo.Clear();
		Log.Message("[Locked & Loaded] Rebalanced " + changed + " ammo recipes: smaller batches, higher costs and propellant.");
	}
}
