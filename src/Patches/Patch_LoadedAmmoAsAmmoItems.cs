// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>
/// A loaded laser weapon carries one pack's mass and bulk, not one per shot.
/// </summary>
[HarmonyPatch]
public static class Patch_LoadedAmmoAsAmmoItems
{
	//// References and State
	
	private static readonly MethodInfo curMagCountGetter = AccessTools.PropertyGetter(typeof(CompAmmoUser), nameof(CompAmmoUser.CurMagCount));
	private static readonly MethodInfo replacement = AccessTools.Method(typeof(LaserChargePacks), nameof(LaserChargePacks.LoadedAmmoItems));
	
	private static readonly List<MethodBase> targets = CallSites.In(curMagCountGetter, "CombatExtended.StatPart_LoadedAmmo");
	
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
		return CallSites.Redirect(instructions, curMagCountGetter, replacement);
	}
}
