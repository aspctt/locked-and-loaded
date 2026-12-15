// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Makes gestating mechanoids cost more components. Every recipe that produces a mechanoid
/// needs half again as many industrial components, and at least one, and mechs that need
/// high mechtech also need an advanced component. It walks the DefDatabase, so other mods'
/// mechs are covered too. Recipes that already take advanced components are the top tier
/// mechs, priced around their chips, and are left alone.
/// </summary>
public static class MechGestationCosts
{
	//// Constants
	
	public const double INDUSTRIAL_COMPONENT_FACTOR = 1.5;
	
	// Light mechs made of steel and a subcore need this many industrial components too
	public const int MINIMUM_INDUSTRIAL_COMPONENTS = 1;
	
	// Added to every mech gated behind high mechtech
	public const int ADVANCED_COMPONENTS_ADDED = 1;
	
	// A high tier mech that ends up needing this many industrial components gives some of them
	// back, since the advanced component now carries part of its price
	public const int COMPENSATION_THRESHOLD = 12;
	public const int COMPENSATION = 4;
	
	// Ultra mechtech builds on high mechtech, and so does modded mech research for the same tier
	// (Alpha Mechs' heavy and ultra heavy projects, for example). Looking for this one project
	// anywhere among a recipe's prerequisites catches all of them.
	private const string HIGH_MECHTECH_DEF_NAME = "HighMechtech";
	
	//// References and State
	
	private static ResearchProjectDef? highMechtech;
	private static bool hasApplied;
	
	//// Private Functions
	
	private static bool IsMechRecipe(RecipeDef recipe)
	{
		ThingDef? product = recipe.ProducedThingDef;
		return product?.race != null && product.race.IsMechanoid;
	}
	
	/// <summary>
	/// Any ingredient that accepts advanced components counts, so a modded recipe that takes
	/// them through a wider filter is skipped too instead of getting a second one.
	/// </summary>
	private static bool UsesAdvancedComponents(RecipeDef recipe)
	{
		for (int i = 0; i < recipe.ingredients.Count; i++)
		{
			if (recipe.ingredients[i].filter.Allows(ThingDefOf.ComponentSpacer))
			{
				return true;
			}
		}
		return false;
	}
	
	/// <summary>
	/// Walks a project's prerequisites, hidden ones included. The visited set keeps a modded
	/// research tree that loops back on itself from recursing forever.
	/// </summary>
	private static bool BuildsOnHighMechtech(ResearchProjectDef? project, HashSet<ResearchProjectDef> visited)
	{
		if (project == null || !visited.Add(project))
		{
			return false;
		}
		if (project == highMechtech)
		{
			return true;
		}
		return AnyBuildsOnHighMechtech(project.prerequisites, visited) || AnyBuildsOnHighMechtech(project.hiddenPrerequisites, visited);
	}
	
	private static bool AnyBuildsOnHighMechtech(List<ResearchProjectDef>? projects, HashSet<ResearchProjectDef> visited)
	{
		if (projects == null)
		{
			return false;
		}
		
		for (int i = 0; i < projects.Count; i++)
		{
			if (BuildsOnHighMechtech(projects[i], visited))
			{
				return true;
			}
		}
		return false;
	}
	
	private static bool NeedsHighMechtech(RecipeDef recipe)
	{
		// Without Biotech there is no mechtech research to gate anything
		if (highMechtech == null)
		{
			return false;
		}
		
		HashSet<ResearchProjectDef> visited = new();
		return BuildsOnHighMechtech(recipe.researchPrerequisite, visited) || AnyBuildsOnHighMechtech(recipe.researchPrerequisites, visited);
	}
	
	/// <summary>
	/// Half again as many as the recipe asks for, rounded half up so 3 become 5. A recipe
	/// without any gets the minimum as a new ingredient.
	/// </summary>
	private static IngredientCount ScaleIndustrialComponents(RecipeDef recipe)
	{
		IngredientCount? industrialComponents = RecipeIngredients.FindFixed(recipe, ThingDefOf.ComponentIndustrial);
		if (industrialComponents == null)
		{
			return RecipeIngredients.AddFixed(recipe, ThingDefOf.ComponentIndustrial, MINIMUM_INDUSTRIAL_COMPONENTS);
		}
		
		industrialComponents.SetBaseCount(Math.Max(MINIMUM_INDUSTRIAL_COMPONENTS, (int)Math.Round(industrialComponents.GetBaseCount() * INDUSTRIAL_COMPONENT_FACTOR, MidpointRounding.AwayFromZero)));
		return industrialComponents;
	}
	
	/// <summary>
	/// Adds the advanced component a high tier mech needs. Runs after the industrial ones are
	/// scaled, so the compensation looks at the new count.
	/// </summary>
	private static void AddAdvancedComponent(RecipeDef recipe, IngredientCount industrialComponents)
	{
		if (industrialComponents.GetBaseCount() >= COMPENSATION_THRESHOLD)
		{
			industrialComponents.SetBaseCount(industrialComponents.GetBaseCount() - COMPENSATION);
		}
		RecipeIngredients.AddFixed(recipe, ThingDefOf.ComponentSpacer, ADVANCED_COMPONENTS_ADDED);
	}
	
	//// Public API
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Biotech's research project, absent when Biotech is off
		highMechtech = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(HIGH_MECHTECH_DEF_NAME);
		
		// Reprice every mech recipe
		int changed = 0;
		int withAdvanced = 0;
		List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading;
		for (int i = 0; i < recipes.Count; i++)
		{
			RecipeDef recipe = recipes[i];
			if (!IsMechRecipe(recipe) || UsesAdvancedComponents(recipe))
			{
				continue;
			}
			IngredientCount industrialComponents = ScaleIndustrialComponents(recipe);
			if (NeedsHighMechtech(recipe))
			{
				AddAdvancedComponent(recipe, industrialComponents);
				withAdvanced++;
			}
			RecipeIngredients.ClearCache(recipe);
			changed++;
		}
		
		Log.Message("[Locked & Loaded] Raised the component cost of " + changed + " mech gestation recipes, " + withAdvanced + " of them now also need an advanced component.");
	}
}
