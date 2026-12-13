// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using System.Linq;
using CombatExtended;
using RimWorld;
using Verse;
using Verse.AI;

namespace LockedAndLoaded;

/// <summary>
/// This mod lowers Combat Extended's ammo stack limits. While a save loads, Thing.SpawnSetup
/// cuts every stack over its limit down to the limit and the rest is lost. The extra is held
/// back here instead and put down as new stacks once the map has finished loading.
/// </summary>
public static class OversizedAmmoStacks
{
	//// References and State
	
	private static readonly List<(Thing thing, int extra)> heldBack = new();
	
	//// Private Functions
	
	/// <summary>Spawning an item never replaces what is already on its cell, but this makes sure of it.</summary>
	private static bool WipesAnything(Thing piece, IntVec3 cell, Map map)
	{
		List<Thing> things = cell.GetThingList(map);
		for (int i = 0; i < things.Count; i++)
		{
			if (GenSpawn.SpawningWipes(piece.def, things[i].def))
			{
				return true;
			}
		}
		return false;
	}
	
	private static bool CanHold(Thing piece, IntVec3 cell, Map map, IntVec3 origin)
	{
		if (cell.Fogged(map) || !GenSpawn.CanSpawnAt(piece.def, cell, map) || cell.GetItemCount(map) >= cell.GetMaxItemsAllowedInCell(map))
		{
			return false;
		}
		// Storage buildings only, so doorways, benches and beds stay clear
		Building edifice = cell.GetEdifice(map);
		if (edifice != null && !(edifice is IHaulDestination destination && destination.Accepts(piece)))
		{
			return false;
		}
		if (WipesAnything(piece, cell, map))
		{
			return false;
		}
		return map.reachability.CanReach(origin, cell, PathEndMode.OnCell, TraverseMode.PassDoors, Danger.Deadly);
	}
	
	private static bool TryPlace(Thing piece, IntVec3 origin, Map map)
	{
		bool IsClear(IntVec3 cell) => !WipesAnything(piece, cell, map);
		int DistanceToOrigin(IntVec3 cell) => cell.DistanceToSquared(origin);
		
		// RimWorld's own search for dropped items, up to about 13 cells out. It tops up partial stacks
		// of the same ammo, uses free cells and shelf slots, and skips cells that are already full.
		if (GenPlace.TryPlaceThing(piece, origin, map, ThingPlaceMode.Near, extraValidator: IsClear))
		{
			return true;
		}
		// Nothing left nearby: the closest free cell anywhere on the map that a colonist can reach.
		// Direct placement fills one cell per call, so a large remainder moves on to the next cell.
		foreach (IntVec3 cell in map.AllCells.OrderBy(DistanceToOrigin))
		{
			if (CanHold(piece, cell, map, origin) && GenPlace.TryPlaceThing(piece, cell, map, ThingPlaceMode.Direct))
			{
				return true;
			}
		}
		return false;
	}
	
	//// Public API
	
	/// <summary>Holds back what a stack has over its limit, if it has any.</summary>
	public static void HoldBackExtra(Thing thing)
	{
		if (!(thing.def is AmmoDef) || thing.stackCount <= thing.def.stackLimit)
		{
			return;
		}
		
		heldBack.Add((thing, thing.stackCount - thing.def.stackLimit));
		thing.stackCount = thing.def.stackLimit;
	}
	
	/// <summary>
	/// Each map spawns its things and then runs FinalizeInit, so everything held back belongs
	/// to the map that just finished, and its regions and rooms are built by now.
	/// </summary>
	public static void PlaceHeldBack()
	{
		if (heldBack.Count == 0)
		{
			return;
		}
		int split = 0;
		int kept = 0;
		foreach ((Thing thing, int extra) in heldBack)
		{
			// Removed while loading, so the whole stack is gone
			if (!thing.Spawned)
			{
				continue;
			}
			Map map = thing.Map;
			IntVec3 origin = thing.Position;
			thing.stackCount += extra;
			// Keeps the hit points and the forbidden flag
			Thing piece = thing.SplitOff(extra);
			if (TryPlace(piece, origin, map))
			{
				split++;
				continue;
			}
			// No room anywhere: the rest goes back on the original stack, which stays over its limit
			// like it was in the save, and gets another try on the next load
			if (!thing.TryAbsorbStack(piece, respectStackLimit: false))
			{
				thing.stackCount += piece.stackCount;
				piece.Destroy();
			}
			kept++;
		}
		heldBack.Clear();
		if (split > 0)
		{
			Log.Message("[Locked & Loaded] Split " + split + " ammo stacks that were over the new stack limits and placed the extra nearby.");
		}
		if (kept > 0)
		{
			Log.Warning("[Locked & Loaded] Found no free cell for the extra ammo of " + kept + " stacks. They stay over their stack limit and are split again on the next load.");
		}
	}
}
