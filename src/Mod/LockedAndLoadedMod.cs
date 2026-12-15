// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using HarmonyLib;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Mod entry point. RimWorld creates this once at startup, before any defs are loaded, and
/// it applies every Harmony patch in the assembly. The patches tied to an optional mod skip
/// themselves through a Prepare method.
/// </summary>
public class LockedAndLoadedMod : Verse.Mod
{
	//// Constants
	
	public const string PACKAGE_ID = "aspctt.lockedandloaded";
	
	//// Public API
	
	public LockedAndLoadedMod(ModContentPack content) : base(content)
	{
		// Harmony 3 wants the assembly named, since working it out from the caller can fail
		// once the runtime inlines this constructor.
		new Harmony(PACKAGE_ID).PatchAll(typeof(LockedAndLoadedMod).Assembly);
	}
}
