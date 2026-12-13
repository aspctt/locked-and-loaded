// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using CombatExtended;
using HarmonyLib;

namespace LockedAndLoaded.Patches;

/// <summary>
/// The magazine size on the def read as ammo items: reward ammo, loadout defaults and ad
/// hoc loadouts.
/// </summary>
[HarmonyPatch]
public static class Patch_DefMagazineSizeAsAmmoItems
{
	//// References and State
	
	private static readonly FieldInfo magazineSizeField = AccessTools.Field(typeof(CompProperties_AmmoUser), nameof(CompProperties_AmmoUser.magazineSize));
	private static readonly MethodInfo replacement = AccessTools.Method(typeof(LaserChargePacks), nameof(LaserChargePacks.MagazineInAmmoItems), new[] { typeof(CompProperties_AmmoUser) });
	
	private static readonly List<MethodBase> targets = CallSites.In(
		magazineSizeField,
		"CombatExtended.CE_ThingSetMakerUtility",
		"CombatExtended.Dialog_ManageLoadouts",
		"CombatExtended.Loadout"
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
		foreach (CodeInstruction instruction in instructions)
		{
			// Only reads are redirected, a write to the field stays a write
			if (instruction.opcode == OpCodes.Ldfld && Equals(instruction.operand, magazineSizeField))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = replacement;
			}
			yield return instruction;
		}
	}
}
