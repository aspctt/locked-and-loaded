// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>
/// Magazine size read as ammo items: reload checks, AI ammo pickup and mech ammo.
/// </summary>
[HarmonyPatch]
public static class Patch_MagazineSizeAsAmmoItems
{
	//// References and State
	
	private static readonly MethodInfo magSizeGetter = AccessTools.PropertyGetter(typeof(CompAmmoUser), nameof(CompAmmoUser.MagSize));
	private static readonly MethodInfo replacement = AccessTools.Method(typeof(LaserChargePacks), nameof(LaserChargePacks.MagazineInAmmoItems), new[] { typeof(CompAmmoUser) });
	
	private static readonly List<MethodBase> targets = CallSites.In(
		magSizeGetter,
		"CombatExtended.JobGiver_CheckReload",
		"CombatExtended.JobGiver_TakeAndEquip",
		"CombatExtended.CompMechAmmo"
	);
	
	//// Event Wiring
	
	[HarmonyPrepare]
	public static bool Prepare()
	{
		return targets.Count > 0;
	}
	
	[HarmonyTargetMethods]
	public static IEnumerable<MethodBase> TargetMethods()
	{
		return targets;
	}
	
	[HarmonyTranspiler]
	public static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions)
	{
		return CallSites.Redirect(instructions, magSizeGetter, replacement);
	}
}
