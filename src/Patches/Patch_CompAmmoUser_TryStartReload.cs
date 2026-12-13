// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Reloading unloads first. Without a spare pack that would throw the current charge away
/// for nothing, so the reload is refused.
/// </summary>
[HarmonyPatch(typeof(CompAmmoUser), nameof(CompAmmoUser.TryStartReload))]
public static class Patch_CompAmmoUser_TryStartReload
{
	//// Event Wiring
	
	[HarmonyPrefix]
	public static bool OnStartingReload(CompAmmoUser __instance)
	{
		if (!LaserChargePacks.UsesPacks(__instance) || !__instance.UseAmmo || !__instance.HasMagazine)
		{
			return true;
		}
		if (__instance.CurMagCount <= 0 || __instance.HasAmmo)
		{
			return true;
		}
		
		Pawn wielder = __instance.Wielder;
		if (wielder != null && wielder.IsColonistPlayerControlled)
		{
			Messages.Message("LAL_NoSpareChargePack".Translate(wielder.LabelShort), wielder, MessageTypeDefOf.RejectInput, false);
		}
		return false;
	}
}
