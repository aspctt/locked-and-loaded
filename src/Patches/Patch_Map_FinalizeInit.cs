// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>Puts down the ammo that was held back while the map's things spawned.</summary>
[HarmonyPatch(typeof(Map), nameof(Map.FinalizeInit))]
public static class Patch_Map_FinalizeInit
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnMapReady()
	{
		OversizedAmmoStacks.PlaceHeldBack();
	}
}
