// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Marks a recipe as a smelting bill and says what it takes. The startup pass fills its
/// filters.
/// </summary>
public class SmeltingExtension : DefModExtension
{
	//// References and State
	
	// Combat Extended ammo categories this bill takes
	public List<ThingCategoryDef> ammoCategories = new();
	
	// Ammo outside every bill's categories goes to the bill whose range holds its mass per round
	public FloatRange otherAmmoMass = new(-1f, -1f);
	
	// Takes single-use launchers instead of ammo
	public bool singleUseLaunchers;
}
