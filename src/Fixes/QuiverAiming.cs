// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Vanilla Apparel Expanded - Accessories' quiver is meant to make bows fire faster. It
/// does that through a ranged cooldown factor, which never reaches the aiming that makes
/// up most of a shot under Combat Extended. Here the quiver also shortens the aiming
/// warmup of the neolithic and medieval weapons that fire what a quiver holds: arrows and
/// crossbow bolts. Tech level alone would let it speed up flintlocks, slings and thrown
/// bombs as well.
/// </summary>
public static class QuiverAiming
{
	//// Constants
	
	public const float WARMUP_FACTOR = 0.5f;
	
	private const string QUIVER_MOD_ID = "VanillaExpanded.VAEAccessories";
	private const string QUIVER_DEF_NAME = "VAEA_Apparel_Quiver";
	
	// Combat Extended's ammo categories for what goes in a quiver
	private static readonly string[] QUIVER_AMMO_CATEGORY_NAMES = { "AmmoArrows", "AmmoGreatArrows", "AmmoCrossbowBolts" };
	
	//// References and State
	
	private static readonly HashSet<ThingDef> quiverWeapons = new();
	private static ThingDef? quiver;
	private static bool hasApplied;
	
	// Looked up through the mod list rather than ModsConfig, which misses a Workshop copy
	// that RimWorld renamed because a local copy of the same mod is also installed
	public static bool IsQuiverModActive => ModLister.GetActiveModWithIdentifier(QUIVER_MOD_ID, ignorePostfix: true) != null;
	
	//// Private Functions
	
	private static bool IsPrimitive(ThingDef weapon)
	{
		return weapon.techLevel == TechLevel.Neolithic || weapon.techLevel == TechLevel.Medieval;
	}
	
	private static bool IsQuiverAmmo(AmmoDef? ammo, List<ThingCategoryDef> quiverAmmoCategories)
	{
		if (ammo?.thingCategories == null)
		{
			return false;
		}
		
		for (int i = 0; i < quiverAmmoCategories.Count; i++)
		{
			if (ammo.thingCategories.Contains(quiverAmmoCategories[i]))
			{
				return true;
			}
		}
		return false;
	}
	
	private static bool FiresQuiverAmmo(ThingDef weapon, List<ThingCategoryDef> quiverAmmoCategories)
	{
		List<AmmoLink>? links = weapon.GetCompProperties<CompProperties_AmmoUser>()?.ammoSet?.ammoTypes;
		if (links == null)
		{
			return false;
		}
		
		for (int i = 0; i < links.Count; i++)
		{
			if (IsQuiverAmmo(links[i].ammo, quiverAmmoCategories))
			{
				return true;
			}
		}
		return false;
	}
	
	private static bool IsWearingQuiver(Pawn pawn)
	{
		List<Apparel>? wornApparel = pawn.apparel?.WornApparel;
		if (wornApparel == null)
		{
			return false;
		}
		
		for (int i = 0; i < wornApparel.Count; i++)
		{
			if (wornApparel[i].def == quiver)
			{
				return true;
			}
		}
		return false;
	}
	
	//// Public API
	
	/// <summary>The weapon is checked before the apparel, so the guns that fire most shots leave early.</summary>
	public static bool ShortensWarmup(Verb_LaunchProjectileCE verb)
	{
		ThingWithComps weapon = verb.EquipmentSource;
		if (weapon == null || !quiverWeapons.Contains(weapon.def))
		{
			return false;
		}
		
		Pawn shooter = verb.CasterPawn;
		return shooter != null && IsWearingQuiver(shooter);
	}
	
	public static void Apply()
	{
		if (hasApplied || !IsQuiverModActive)
		{
			return;
		}
		hasApplied = true;
		
		// Find the quiver
		quiver = DefDatabase<ThingDef>.GetNamedSilentFail(QUIVER_DEF_NAME);
		if (quiver == null)
		{
			Log.Warning("[Locked & Loaded] Vanilla Apparel Expanded - Accessories is active but has no " + QUIVER_DEF_NAME + ". The quiver does not shorten aiming.");
			return;
		}
		
		// Collect the weapons it speeds up
		List<ThingCategoryDef> quiverAmmoCategories = new();
		for (int i = 0; i < QUIVER_AMMO_CATEGORY_NAMES.Length; i++)
		{
			ThingCategoryDef category = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(QUIVER_AMMO_CATEGORY_NAMES[i]);
			if (category != null)
			{
				quiverAmmoCategories.Add(category);
			}
		}
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
		for (int i = 0; i < defs.Count; i++)
		{
			ThingDef def = defs[i];
			if (def.IsRangedWeapon && IsPrimitive(def) && FiresQuiverAmmo(def, quiverAmmoCategories))
			{
				quiverWeapons.Add(def);
			}
		}
		
		// Say what it does where the player reads about it
		quiver.description += "\n\n" + "LAL_QuiverAiming".Translate(WARMUP_FACTOR.ToStringPercent());
		
		Log.Message("[Locked & Loaded] The quiver cuts the aiming time of " + quiverWeapons.Count + " bows and crossbows to " + WARMUP_FACTOR.ToStringPercent() + ".");
	}
}
