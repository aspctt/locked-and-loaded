// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CombatExtended;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Laser charge packs. In Combat Extended a pack is one shot. Here a pack is one full
/// charge: a reload uses exactly one and fills the magazine, whatever its size, and a
/// partly used charge cannot be taken back out.
///
/// The magazine still counts shots, so firing, bursts and the ammo readout work as
/// before. What changes is every place where CE compares shots with the ammo items a pawn
/// carries. The classes in Patches have those see one pack per magazine.
///
/// Turret guns are left out. They are reloaded by haulers through a different path and
/// keep CE's behaviour.
/// </summary>
public static class LaserChargePacks
{
	//// Constants
	
	// Packs a generated pawn starts with
	public const int GENERATED_PACKS_MINIMUM = 3;
	public const int GENERATED_PACKS_MAXIMUM = 5;
	
	// Packs an AI pawn carries at most when it picks ammo up
	public const int CARRIED_PACKS_LIMIT = 4;
	
	private const string PACK_CATEGORY_DEF_NAME = "AmmoLaserChargePack";
	private const string NO_OPPORTUNISTIC_RELOAD_TAG = "OpportunisticReloadDisabled";
	private const string GENERIC_AMMO_DEF_NAME_PREFIX = "GenericAmmo-";
	
	//// References and State
	
	private static readonly HashSet<AmmoSetDef> packSets = new();
	
	private static ThingCategoryDef? packCategory;
	private static bool hasApplied;
	
	//// Private Functions
	
	private static bool ContainsPack(AmmoSetDef set)
	{
		if (set.ammoTypes == null)
		{
			return false;
		}
		for (int i = 0; i < set.ammoTypes.Count; i++)
		{
			if (set.ammoTypes[i].ammo != null && IsPack(set.ammoTypes[i].ammo))
			{
				return true;
			}
		}
		return false;
	}
	
	private static HashSet<ThingDef> CollectTurretGuns()
	{
		HashSet<ThingDef> turretGuns = new();
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
		for (int i = 0; i < defs.Count; i++)
		{
			ThingDef? turretGun = defs[i].building?.turretGunDef;
			if (turretGun != null)
			{
				turretGuns.Add(turretGun);
			}
		}
		return turretGuns;
	}
	
	//// Public API
	
	/// <summary>False for everything until the startup pass has run.</summary>
	public static bool IsPack(ThingDef def)
	{
		return packCategory != null && def is AmmoDef && def.thingCategories != null && def.thingCategories.Contains(packCategory);
	}
	
	public static bool UsesPacks(CompProperties_AmmoUser? props)
	{
		return props?.ammoSet != null && packSets.Contains(props.ammoSet);
	}
	
	public static bool UsesPacks(CompAmmoUser gun)
	{
		return gun.turret == null && gun.CurAmmoSet != null && packSets.Contains(gun.CurAmmoSet);
	}
	
	/// <summary>What a magazine holds, counted in ammo items instead of shots.</summary>
	public static int MagazineInAmmoItems(CompAmmoUser gun)
	{
		return UsesPacks(gun) ? 1 : gun.MagSize;
	}
	
	public static int MagazineInAmmoItems(CompProperties_AmmoUser props)
	{
		return UsesPacks(props) ? 1 : props.magazineSize;
	}
	
	/// <summary>What is loaded right now, counted in ammo items instead of shots.</summary>
	public static int LoadedAmmoItems(CompAmmoUser gun)
	{
		if (!UsesPacks(gun))
		{
			return gun.CurMagCount;
		}
		
		return gun.CurMagCount > 0 ? 1 : 0;
	}
	
	/// <summary>The spare ammo a pawn carries, counted in shots.</summary>
	public static int SpareShots(CompAmmoUser gun)
	{
		return UsesPacks(gun) ? gun.MagsLeft * Math.Max(1, gun.MagSize) : gun.MagsLeft;
	}
	
	public static int CarriedPacks(Pawn pawn)
	{
		if (pawn.inventory == null)
		{
			return 0;
		}
		int count = 0;
		ThingOwner<Thing> container = pawn.inventory.innerContainer;
		for (int i = 0; i < container.Count; i++)
		{
			if (IsPack(container[i].def))
			{
				count += container[i].stackCount;
			}
		}
		return count;
	}
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Find the packs and the ammo sets that fire from them
		packCategory = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(PACK_CATEGORY_DEF_NAME);
		List<AmmoSetDef> sets = DefDatabase<AmmoSetDef>.AllDefsListForReading;
		for (int i = 0; i < sets.Count; i++)
		{
			if (ContainsPack(sets[i]))
			{
				packSets.Add(sets[i]);
			}
		}
		
		// CE builds its "ammo for this gun" loadout entries in a static constructor, with a
		// magazine's worth of shots as the default count. Make sure they exist before fixing them.
		RuntimeHelpers.RunClassConstructor(typeof(LoadoutGenericDef).TypeHandle);
		
		// Set up every hand weapon that uses one of them
		int changed = 0;
		HashSet<ThingDef> turretGuns = CollectTurretGuns();
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
		for (int i = 0; i < defs.Count; i++)
		{
			ThingDef def = defs[i];
			CompProperties_AmmoUser props = def.GetCompProperties<CompProperties_AmmoUser>();
			if (!UsesPacks(props) || turretGuns.Contains(def))
			{
				continue;
			}
			
			// CE reads this as the ammo items one magazine is worth, for spawning and picking up
			props.AmmoGenPerMagOverride = 1;
			def.SetStatBaseValue(CE_StatDefOf.AmmoGenPerMagOverride, 1f);
			
			// Topping up a half-used magazine would throw the rest of its charge away
			if (def.weaponTags == null)
			{
				def.weaponTags = new List<string>();
			}
			if (!def.weaponTags.Contains(NO_OPPORTUNISTIC_RELOAD_TAG))
			{
				def.weaponTags.Add(NO_OPPORTUNISTIC_RELOAD_TAG);
			}
			
			// A loadout that asks for this gun's ammo starts at one pack
			LoadoutGenericDef genericAmmo = DefDatabase<LoadoutGenericDef>.GetNamedSilentFail(GENERIC_AMMO_DEF_NAME_PREFIX + def.defName);
			if (genericAmmo != null)
			{
				genericAmmo.defaultCount = 1;
			}
			changed++;
		}
		
		Log.Message("[Locked & Loaded] Set up " + changed + " laser weapons to use one charge pack per reload.");
	}
}
