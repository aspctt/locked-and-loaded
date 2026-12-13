// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Marks an ammo recipe that is balanced by hand in XML, so the startup pass in AmmoRecipes
/// leaves it alone. The XML names this class, so renaming it means changing the XML too.
/// </summary>
public class HandTunedRecipe : DefModExtension
{
}
