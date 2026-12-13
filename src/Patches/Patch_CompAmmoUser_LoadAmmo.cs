// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// CE loads the last pack of a stack as a single shot. Whenever a pack went in, the
/// magazine is full.
/// </summary>
[HarmonyPatch(typeof(CompAmmoUser), nameof(CompAmmoUser.LoadAmmo))]
public static class Patch_CompAmmoUser_LoadAmmo
{
	//// Types
	
	public struct LoadState
	{
		public Thing pack;
		public int stackCount;
		public ThingOwner owner;
	}
	
	//// Event Wiring
	
	[HarmonyPrefix]
	public static void OnLoadingAmmo(CompAmmoUser __instance, Thing ammo, out LoadState __state)
	{
		__state = default;
		if (!LaserChargePacks.UsesPacks(__instance) || !__instance.UseAmmo || !__instance.HasMagazine)
		{
			return;
		}
		
		// Find the pack CE is about to load, the same way it does
		Thing pack = ammo;
		if (pack == null && !__instance.TryFindAmmoInInventory(out pack))
		{
			return;
		}
		if (!LaserChargePacks.IsPack(pack.def))
		{
			return;
		}
		__state = new LoadState
		{
			pack = pack,
			stackCount = pack.stackCount,
			owner = pack.holdingOwner,
		};
	}
	
	[HarmonyPostfix]
	public static void OnAmmoLoaded(CompAmmoUser __instance, LoadState __state)
	{
		Thing pack = __state.pack;
		if (pack == null)
		{
			return;
		}
		
		bool wasUsed = pack.Destroyed || pack.stackCount < __state.stackCount || pack.holdingOwner != __state.owner;
		if (wasUsed)
		{
			__instance.CurMagCount = __instance.MagSize;
		}
	}
}
