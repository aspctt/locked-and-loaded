// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>Holds back the part of an ammo stack the game would cut off while a save loads.</summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.SpawnSetup))]
public static class Patch_Thing_SpawnSetup
{
	//// Event Wiring
	
	[HarmonyPrefix]
	public static void OnSpawning(Thing __instance, bool respawningAfterLoad)
	{
		if (respawningAfterLoad)
		{
			OversizedAmmoStacks.HoldBackExtra(__instance);
		}
	}
}
