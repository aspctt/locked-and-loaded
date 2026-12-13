// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>
/// The AI adds loaded shots and carried ammo items to judge how much it has left to fire.
/// </summary>
[HarmonyPatch]
public static class Patch_SpareAmmoAsShots
{
	//// References and State
	
	private static readonly MethodInfo magsLeftGetter = AccessTools.PropertyGetter(typeof(CompAmmoUser), nameof(CompAmmoUser.MagsLeft));
	private static readonly MethodInfo replacement = AccessTools.Method(typeof(LaserChargePacks), nameof(LaserChargePacks.SpareShots));
	
	private static readonly List<MethodBase> targets = CallSites.In(magsLeftGetter, "CombatExtended.AI.CompFireSelection");
	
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
		return CallSites.Redirect(instructions, magsLeftGetter, replacement);
	}
}
