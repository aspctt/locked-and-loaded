// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>Has Combat Extended's hold tracker count loaded rounds the way LoadoutCounting does.</summary>
[HarmonyPatch]
public static class Patch_Utility_HoldTracker_LoadedRounds
{
	//// Constants
	
	private const string HOLD_TRACKER_TYPE_NAME = "CombatExtended.Utility_HoldTracker";
	
	//// References and State
	
	private static readonly MethodInfo curMagCountGetter = AccessTools.PropertyGetter(typeof(CompAmmoUser), nameof(CompAmmoUser.CurMagCount));
	private static readonly MethodInfo countedLoadedRoundsMethod = AccessTools.Method(typeof(LoadoutCounting), nameof(LoadoutCounting.CountedLoadedRounds));
	
	//// Event Wiring
	
	[HarmonyTargetMethods]
	public static IEnumerable<MethodBase> TargetMethods()
	{
		// The class is internal to CE, so it is looked up by name
		yield return AccessTools.Method(HOLD_TRACKER_TYPE_NAME + ":GetStorageByThingDef");
		yield return AccessTools.Method(HOLD_TRACKER_TYPE_NAME + ":GetMagazineAwareStackCount");
	}
	
	[HarmonyTranspiler]
	public static IEnumerable<CodeInstruction> RedirectLoadedRounds(IEnumerable<CodeInstruction> instructions)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			if (instruction.Calls(curMagCountGetter))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = countedLoadedRoundsMethod;
			}
			yield return instruction;
		}
	}
}
