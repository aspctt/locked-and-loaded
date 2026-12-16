// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Collections.Generic;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Puts the machinist, a tribal gun-user with Vanilla Weapons Expanded - Makeshift's guns,
/// next to Combat Extended's thunderer: in every pawn group the thunderer appears in, at
/// the thunderer's weight. Combat Extended adds the thunderer to tribal factions by list
/// position, Biotech's tribes included, so matching the thunderer at runtime covers each
/// of those and any other mod's faction that lists it, without repeating the positions.
/// The machinist only exists when the makeshift mod is loaded.
/// </summary>
public static class TribalMachinists
{
	//// Constants
	
	private const string THUNDERER_DEF_NAME = "CE_Tribal_Gunner";
	private const string MACHINIST_DEF_NAME = "LAL_Tribal_Machinist";
	
	//// References and State
	
	private static bool hasApplied;
	
	//// Private Functions
	
	/// <summary>Appends a machinist at the same weight for each thunderer in the list, and returns how many it added.</summary>
	private static int AddBesideThunderers(List<PawnGenOption>? options, PawnKindDef thunderer, PawnKindDef machinist)
	{
		if (options == null)
		{
			return 0;
		}
		
		// Collect first, so the loop does not walk over what it adds
		List<PawnGenOption> machinistOptions = new();
		for (int i = 0; i < options.Count; i++)
		{
			if (options[i].kind == thunderer)
			{
				machinistOptions.Add(new PawnGenOption { kind = machinist, selectionWeight = options[i].selectionWeight });
			}
		}
		options.AddRange(machinistOptions);
		return machinistOptions.Count;
	}
	
	//// Public API
	
	public static void Apply()
	{
		if (hasApplied)
		{
			return;
		}
		hasApplied = true;
		
		// Both kinds have to exist: the machinist needs the makeshift mod
		PawnKindDef machinist = DefDatabase<PawnKindDef>.GetNamedSilentFail(MACHINIST_DEF_NAME);
		if (machinist == null)
		{
			return;
		}
		PawnKindDef thunderer = DefDatabase<PawnKindDef>.GetNamedSilentFail(THUNDERER_DEF_NAME);
		if (thunderer == null)
		{
			Log.Warning("[Locked & Loaded] Combat Extended has no " + THUNDERER_DEF_NAME + ". Tribes get no machinists.");
			return;
		}
		
		// Picks weigh each kind by its combat power as well, so the machinist copies it.
		// Combat Extended's vanilla combat power setting has already been applied to the
		// thunderer by now.
		machinist.combatPower = thunderer.combatPower;
		
		// Add it wherever the thunderer appears
		int addedCount = 0;
		int factionCount = 0;
		List<FactionDef> factions = DefDatabase<FactionDef>.AllDefsListForReading;
		for (int i = 0; i < factions.Count; i++)
		{
			List<PawnGroupMaker>? groupMakers = factions[i].pawnGroupMakers;
			if (groupMakers == null)
			{
				continue;
			}
			
			int addedToFaction = 0;
			for (int j = 0; j < groupMakers.Count; j++)
			{
				PawnGroupMaker groupMaker = groupMakers[j];
				addedToFaction += AddBesideThunderers(groupMaker.options, thunderer, machinist);
				addedToFaction += AddBesideThunderers(groupMaker.traders, thunderer, machinist);
				addedToFaction += AddBesideThunderers(groupMaker.carriers, thunderer, machinist);
				addedToFaction += AddBesideThunderers(groupMaker.guards, thunderer, machinist);
			}
			if (addedToFaction > 0)
			{
				addedCount += addedToFaction;
				factionCount++;
			}
		}
		
		Log.Message("[Locked & Loaded] Added the machinist next to the thunderer in " + addedCount + " places across " + factionCount + " factions.");
	}
}
