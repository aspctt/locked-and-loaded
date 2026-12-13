// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using CombatExtended;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Combat Extended's flamethrower streams fly so flat that a few degrees of spread or
/// recoil carry them several times past the weapon's range. Heavier gravity bends the
/// stream into an arc that comes down close to where it was aimed.
///
/// The projectiles are shared: a hand flamethrower with a range of 11 fires the same
/// stream as a vehicle turret with a range of 40, and one gravity value cannot suit both.
/// So the gravity is worked out per shot from the range of the weapon that fires it, and
/// put on the projectile def only while that shot is cast. Combat Extended reads it there
/// for the shot angle and copies it onto the projectile at launch.
/// </summary>
public static class FlamethrowerStreams
{
	//// Types
	
	/// <summary>The gravity of one shot, kept so it can be put back once the shot is cast.</summary>
	public struct GravityOverride
	{
		public ProjectilePropertiesCE? projectile;
		public float originalFactor;
	}
	
	//// Constants
	
	// How far the stream can fly at the most, in weapon ranges. Lower lands tighter, but a
	// shooter who overestimates the distance has to stay within reach, or Combat Extended logs a
	// warning and lobs the shot at 45 degrees.
	public const float REACH_PER_RANGE = 1.5f;
	
	// Combat Extended's ammo category for flamethrower fuel
	private const string FUEL_CATEGORY_NAME = "AmmoFlamethrower";
	
	// ProjectilePropertiesCE.GravityPerWidth for a gravity factor of one
	private const float GRAVITY_PER_FACTOR = 9.8f / 5f;
	
	//// References and State
	
	private static readonly Dictionary<ThingDef, ProjectilePropertiesCE> streams = new();
	private static bool hasApplied;
	
	//// Private Functions
	
	private static bool IsFuel(AmmoDef ammo, ThingCategoryDef fuelCategory)
	{
		return ammo.thingCategories != null && ammo.thingCategories.Contains(fuelCategory);
	}
	
	//// Public API
	
	/// <summary>The gravity factor at which a shot at 45 degrees lands REACH_PER_RANGE weapon ranges away.</summary>
	public static float GravityFactorFor(float speed, float range)
	{
		return speed * speed / (range * REACH_PER_RANGE * GRAVITY_PER_FACTOR);
	}
	
	public static GravityOverride BendStream(Verb_LaunchProjectileCE verb)
	{
		GravityOverride gravityOverride = default(GravityOverride);
		ThingDef projectileDef = verb.Projectile;
		if (projectileDef == null || !streams.TryGetValue(projectileDef, out ProjectilePropertiesCE? projectile))
		{
			return gravityOverride;
		}
		float range = verb.EffectiveRange;
		if (range <= 0f)
		{
			return gravityOverride;
		}
		
		// Gravity is only ever raised
		float factor = GravityFactorFor(projectile.speed, range);
		if (factor <= projectile.gravityFactor)
		{
			return gravityOverride;
		}
		
		gravityOverride.projectile = projectile;
		gravityOverride.originalFactor = projectile.gravityFactor;
		projectile.gravityFactor = factor;
		return gravityOverride;
	}
	
	public static void Restore(GravityOverride gravityOverride)
	{
		if (gravityOverride.projectile == null)
		{
			return;
		}
		
		gravityOverride.projectile.gravityFactor = gravityOverride.originalFactor;
	}
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		ThingCategoryDef fuelCategory = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(FUEL_CATEGORY_NAME);
		if (fuelCategory == null)
		{
			Log.Warning("[Locked & Loaded] Combat Extended has no " + FUEL_CATEGORY_NAME + " category. Flamethrower streams keep their gravity.");
			return;
		}
		
		// Collect every projectile that an ammo set fires from flamethrower fuel
		List<AmmoSetDef> ammoSets = DefDatabase<AmmoSetDef>.AllDefsListForReading;
		for (int i = 0; i < ammoSets.Count; i++)
		{
			List<AmmoLink> links = ammoSets[i].ammoTypes;
			if (links == null)
			{
				continue;
			}
			for (int j = 0; j < links.Count; j++)
			{
				AmmoLink link = links[j];
				if (link.ammo == null || !IsFuel(link.ammo, fuelCategory))
				{
					continue;
				}
				if (link.projectile?.projectile is ProjectilePropertiesCE projectile)
				{
					streams[link.projectile] = projectile;
				}
			}
		}
		
		Log.Message("[Locked & Loaded] " + streams.Count + " flamethrower streams now come down within " + REACH_PER_RANGE.ToStringPercent() + " of the range of the weapon that fires them.");
	}
}
