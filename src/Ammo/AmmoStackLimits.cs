// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using CombatExtended;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Lowers the stack limit of every Combat Extended ammo item. It walks the DefDatabase,
/// so calibers added by other mods are covered too. Saves that hold bigger stacks are
/// handled by OversizedAmmoStacks. Laser charge packs are left out, their limit is set by
/// hand in XML.
/// </summary>
public static class AmmoStackLimits
{
	//// Constants
	
	public const float STACK_LIMIT_FACTOR = 0.4f;
	
	//// References and State
	
	private static bool hasApplied;
	
	//// Public API
	
	/// <summary>Hand grenades and javelins are AmmoDefs too, but they are weapons and keep CE's limits.</summary>
	public static bool IsAmmoItem(ThingDef def)
	{
		return def is AmmoDef && !def.IsWeapon;
	}
	
	public static int LoweredLimit(int stackLimit)
	{
		return Math.Max(1, (int)Math.Floor(stackLimit * (double)STACK_LIMIT_FACTOR + 0.5));
	}
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Lower every ammo item's limit
		int changed = 0;
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
		for (int i = 0; i < defs.Count; i++)
		{
			ThingDef def = defs[i];
			if (!IsAmmoItem(def) || LaserChargePacks.IsPack(def))
			{
				continue;
			}
			int lowered = LoweredLimit(def.stackLimit);
			if (lowered == def.stackLimit)
			{
				continue;
			}
			def.stackLimit = lowered;
			changed++;
		}
		
		Log.Message("[Locked & Loaded] Lowered the stack limit of " + changed + " ammo types to " + STACK_LIMIT_FACTOR.ToStringPercent() + " of Combat Extended's.");
	}
}
