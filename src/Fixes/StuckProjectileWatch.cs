// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using CombatExtended;
using UnityEngine;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Combat Extended projectiles sometimes stop in mid-air and never land. A projectile
/// marks itself as landed before it works out its impact, so when the impact fails it
/// stays on the map and its tick does nothing from then on.
///
/// The watch looks at the map's projectiles once every SCAN_INTERVAL ticks and removes the
/// ones that sat on the same spot for STUCK_TICKS. It runs from the map instead of the
/// projectile's tick, so a projectile whose tick throws or never runs is caught too, and
/// a bullet that lands within one interval costs a single lookup at most.
/// </summary>
public class StuckProjectileWatch : MapComponent
{
	//// Types
	
	private struct Sighting
	{
		public Vector3 position;
		public int sinceTick;
	}
	
	//// Constants
	
	private const int SCAN_INTERVAL = 60;
	private const int STUCK_TICKS = 180;
	
	// Squared cells. Anything slower than this between two scans counts as standing still.
	private const float MOVED_DISTANCE_SQUARED = 0.0001f;
	
	//// References and State
	
	// Two tables that swap roles every scan, so entries of projectiles that are gone drop out
	// without a cleanup pass and nothing is allocated once the tables have grown.
	private Dictionary<ProjectileCE, Sighting> previousSightings = new();
	private Dictionary<ProjectileCE, Sighting> currentSightings = new();
	private readonly List<ProjectileCE> stuckProjectiles = new();
	
	//// Private Functions
	
	/// <summary>
	/// A landed grenade or charge waits on the spot for its fuse, which can be longer than the
	/// timeout.
	/// </summary>
	private static bool IsWaitingOnFuse(ProjectileCE projectile)
	{
		return projectile is ProjectileCE_Explosive explosive && explosive.ticksToDetonation > 0;
	}
	
	/// <summary>A position that is not a number never compares as moved, so it times out as well.</summary>
	private static bool HasMoved(Vector3 from, Vector3 to)
	{
		return (to - from).sqrMagnitude > MOVED_DISTANCE_SQUARED;
	}
	
	//// Public API
	
	public StuckProjectileWatch(Map map) : base(map)
	{
	}
	
	//// Event Wiring
	
	public override void MapComponentTick()
	{
		int ticksGame = Find.TickManager.TicksGame;
		if (ticksGame % SCAN_INTERVAL != 0)
		{
			return;
		}
		List<Thing> projectiles = map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile);
		if (projectiles.Count == 0 && previousSightings.Count == 0)
		{
			return;
		}
		
		// Compare every projectile with where it was at the last scan
		for (int i = 0; i < projectiles.Count; i++)
		{
			if (!(projectiles[i] is ProjectileCE projectile) || IsWaitingOnFuse(projectile))
			{
				continue;
			}
			Vector3 position = projectile.ExactPosition;
			if (!previousSightings.TryGetValue(projectile, out Sighting sighting) || HasMoved(sighting.position, position))
			{
				sighting.position = position;
				sighting.sinceTick = ticksGame;
			}
			else if (ticksGame - sighting.sinceTick >= STUCK_TICKS)
			{
				stuckProjectiles.Add(projectile);
				continue;
			}
			currentSightings[projectile] = sighting;
		}
		
		// Swap the tables
		Dictionary<ProjectileCE, Sighting> finishedSightings = previousSightings;
		previousSightings = currentSightings;
		currentSightings = finishedSightings;
		currentSightings.Clear();
		
		// Remove the stuck ones, after the loop because destroying edits the map's list
		if (stuckProjectiles.Count == 0)
		{
			return;
		}
		for (int i = 0; i < stuckProjectiles.Count; i++)
		{
			stuckProjectiles[i].Destroy(DestroyMode.Vanish);
		}
		if (Prefs.DevMode)
		{
			Log.Message("[Locked & Loaded] Removed " + stuckProjectiles.Count + " stuck projectile(s) on " + map + ".");
		}
		stuckProjectiles.Clear();
	}
}
