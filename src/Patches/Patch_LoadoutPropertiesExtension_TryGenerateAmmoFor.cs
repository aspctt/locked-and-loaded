// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using CombatExtended;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Generated pawns start with a few packs instead of a magazine count times the magazine
/// size.
/// </summary>
[HarmonyPatch(typeof(LoadoutPropertiesExtension), "TryGenerateAmmoFor")]
public static class Patch_LoadoutPropertiesExtension_TryGenerateAmmoFor
{
	//// Event Wiring
	
	[HarmonyPrefix]
	public static bool OnGeneratingAmmo(ThingWithComps gun, CompInventory inventory, int ammoCount)
	{
		if (ammoCount <= 0)
		{
			return true;
		}
		CompAmmoUser ammoUser = gun.TryGetComp<CompAmmoUser>();
		if (ammoUser == null || !ammoUser.UseAmmo || !LaserChargePacks.UsesPacks(ammoUser) || ammoUser.CurrentAmmo == null)
		{
			return true;
		}
		
		// Give as many packs as fit
		Thing packs = ThingMaker.MakeThing(ammoUser.CurrentAmmo);
		packs.stackCount = Mathf.Clamp(ammoCount, LaserChargePacks.GENERATED_PACKS_MINIMUM, LaserChargePacks.GENERATED_PACKS_MAXIMUM);
		if (inventory.CanFitInInventory(packs, out int fitting) && fitting > 0)
		{
			packs.stackCount = Math.Min(packs.stackCount, fitting);
			inventory.container.TryAdd(packs);
		}
		return false;
	}
}
