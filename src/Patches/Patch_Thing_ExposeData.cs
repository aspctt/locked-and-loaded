// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using HarmonyLib;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Every loaded thing passes through here once all of a save has been read and before
/// anything spawns.
/// </summary>
[HarmonyPatch(typeof(Thing), nameof(Thing.ExposeData))]
public static class Patch_Thing_ExposeData
{
	//// Event Wiring
	
	[HarmonyPostfix]
	public static void OnDataExposed(Thing __instance)
	{
		if (Scribe.mode != LoadSaveMode.PostLoadInit || !LaserChargePacks.IsPack(__instance.def))
		{
			return;
		}
		if (!LaserPackSaveConversion.IsPending)
		{
			return;
		}
		
		LaserPackSaveConversion.ConvertStack(__instance);
	}
}
