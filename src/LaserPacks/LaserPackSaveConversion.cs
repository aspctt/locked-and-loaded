// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System;
using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// In Combat Extended a laser charge pack is one shot, here it is a full charge. A save
/// from before that change would turn every pack it holds into a full charge, so its
/// packs are divided once.
///
/// The flag below is saved with the game. A save that has no flag yet is an older one:
/// its packs are divided while they load, and its loadouts, held items and bills once
/// everything has loaded.
///
/// The division happens before anything spawns, so OversizedAmmoStacks sees the smaller
/// stacks. What still does not fit one stack is placed by that class, which only ever
/// uses free item slots and never moves or replaces what is already on a cell.
/// </summary>
public class LaserPackSaveConversion : GameComponent
{
	//// Constants
	
	// Old packs that make one new pack. About what a new pack costs to make in old packs, and a
	// middling magazine.
	public const int SHOTS_PER_PACK = 30;
	
	//// References and State
	
	private static int convertedStacks;
	
	private bool hasConverted;
	
	/// <summary>
	/// True while an older save is loading. A new game is not converted: it has init data until
	/// its first map is done, and a loading save never does.
	/// </summary>
	public static bool IsPending
	{
		get
		{
			Game game = Current.Game;
			if (game == null || game.InitData != null || Current.ProgramState != ProgramState.MapInitializing)
			{
				return false;
			}
			
			LaserPackSaveConversion conversion = game.GetComponent<LaserPackSaveConversion>();
			return conversion == null || !conversion.hasConverted;
		}
	}
	
	//// Private Functions
	
	private static List<ThingDef> CollectPackDefs()
	{
		List<ThingDef> packs = new();
		List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
		for (int i = 0; i < defs.Count; i++)
		{
			if (LaserChargePacks.IsPack(defs[i]))
			{
				packs.Add(defs[i]);
			}
		}
		return packs;
	}
	
	private static bool AsksForPacks(LoadoutSlot slot, List<ThingDef> packs)
	{
		if (slot.thingDef != null)
		{
			return packs.Contains(slot.thingDef);
		}
		if (slot.genericDef == null)
		{
			return false;
		}
		
		// A generic "ammo for this gun" slot of a laser weapon
		for (int i = 0; i < packs.Count; i++)
		{
			if (slot.genericDef.lambda(packs[i]))
			{
				return true;
			}
		}
		return false;
	}
	
	private static int ConvertLoadouts(List<ThingDef> packs)
	{
		int converted = 0;
		List<Loadout> loadouts = LoadoutManager.Loadouts;
		if (loadouts == null)
		{
			return converted;
		}
		for (int i = 0; i < loadouts.Count; i++)
		{
			List<LoadoutSlot> slots = loadouts[i].OwnSlots;
			for (int j = 0; j < slots.Count; j++)
			{
				if (!AsksForPacks(slots[j], packs))
				{
					continue;
				}
				slots[j].count = Converted(slots[j].count);
				converted++;
			}
		}
		return converted;
	}
	
	private static void ConvertHeldItems(List<ThingDef> packs)
	{
		List<Pawn> pawns = PawnsFinder.AllMapsWorldAndTemporary_Alive;
		for (int i = 0; i < pawns.Count; i++)
		{
			List<HoldRecord> records = LoadoutManager.GetHoldRecords(pawns[i]);
			if (records == null)
			{
				continue;
			}
			for (int j = 0; j < records.Count; j++)
			{
				if (packs.Contains(records[j].thingDef))
				{
					records[j].count = Converted(records[j].count);
				}
			}
		}
	}
	
	/// <summary>Bills that make packs until a target count is reached.</summary>
	private static int ConvertBills()
	{
		int converted = 0;
		List<Map> maps = Find.Maps;
		for (int i = 0; i < maps.Count; i++)
		{
			List<Thing> billGivers = maps[i].listerThings.ThingsInGroup(ThingRequestGroup.PotentialBillGiver);
			for (int j = 0; j < billGivers.Count; j++)
			{
				if (!(billGivers[j] is IBillGiver billGiver) || billGiver.BillStack == null)
				{
					continue;
				}
				List<Bill> bills = billGiver.BillStack.Bills;
				for (int k = 0; k < bills.Count; k++)
				{
					if (!(bills[k] is Bill_Production bill) || bill.recipe?.ProducedThingDef == null || !LaserChargePacks.IsPack(bill.recipe.ProducedThingDef))
					{
						continue;
					}
					bill.targetCount = Converted(bill.targetCount);
					bill.unpauseWhenYouHave = Converted(bill.unpauseWhenYouHave);
					converted++;
				}
			}
		}
		return converted;
	}
	
	//// Public API
	
	/// <summary>The game creates components through this constructor.</summary>
	public LaserPackSaveConversion(Game game)
	{
	}
	
	/// <summary>Rounds up, so the last few old packs still make one charge.</summary>
	public static int Converted(int count)
	{
		if (count <= 0)
		{
			return count;
		}
		
		return Math.Max(1, (count + SHOTS_PER_PACK - 1) / SHOTS_PER_PACK);
	}
	
	public static void ConvertStack(Thing pack)
	{
		pack.stackCount = Converted(pack.stackCount);
		convertedStacks++;
	}
	
	//// Event Wiring
	
	public override void ExposeData()
	{
		Scribe_Values.Look(ref hasConverted, "hasConvertedLaserPacks", false);
	}
	
	public override void StartedNewGame()
	{
		hasConverted = true;
	}
	
	public override void LoadedGame()
	{
		if (hasConverted)
		{
			return;
		}
		hasConverted = true;
		
		// The pack stacks were divided while they loaded. Divide what asks for packs to match.
		List<ThingDef> packs = CollectPackDefs();
		int loadoutSlots = ConvertLoadouts(packs);
		ConvertHeldItems(packs);
		int bills = ConvertBills();
		
		int stacks = convertedStacks;
		convertedStacks = 0;
		if (stacks == 0 && loadoutSlots == 0 && bills == 0)
		{
			return;
		}
		Log.Message("[Locked & Loaded] Converted a save from before laser charge packs were full charges, at " + SHOTS_PER_PACK + " old packs to one: " + stacks + " stacks, " + loadoutSlots + " loadout entries and " + bills + " bills.");
		Messages.Message("LAL_LaserPacksConverted".Translate(SHOTS_PER_PACK), MessageTypeDefOf.NeutralEvent, false);
	}
}
