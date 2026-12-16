// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Runs the passes that edit defs once every mod's defs are loaded. The order matters: the
/// other passes ask which ammo is a laser charge pack, the recipe pass keeps each batch
/// within one stack, so the stack limits have to be lowered first, and the smelting bills
/// give back a share of the rebalanced recipes. The rest stand on their own.
/// </summary>
[StaticConstructorOnStartup]
public static class StartupPasses
{
	//// Event Wiring
	
	static StartupPasses()
	{
		LaserChargePacks.Apply();
		AmmoStackLimits.Apply();
		AmmoRecipes.Apply();
		AmmoSmelting.Apply();
		FlamethrowerStreams.Apply();
		QuiverAiming.Apply();
		MechGestationCosts.Apply();
		TribalMachinists.Apply();
		UnconstrainedCarriedWeight.Apply();
	}
}
