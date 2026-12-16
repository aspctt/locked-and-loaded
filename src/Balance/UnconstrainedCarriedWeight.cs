// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using System.Reflection;
using CombatExtended;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LockedAndLoaded;

/// <summary>
/// Vanilla Races Expanded - Hussar's Unconstrained gene keeps worn gear from slowing its
/// carrier down. It does that by zeroing the movement offsets of worn apparel, which never
/// reaches Combat Extended's carried weight penalty, the one that slows a loaded pawn
/// under Combat Extended. Here the gene also lifts that penalty, and the move speed
/// breakdown says why. Bulk has no movement penalty in Combat Extended, and melee dodge
/// keeps its weight penalty: the gene is about moving freely, not about fighting.
/// </summary>
public static class UnconstrainedCarriedWeight
{
	//// Constants
	
	private const string HUSSAR_MOD_ID = "vanillaracesexpanded.hussar";
	private const string UNCONSTRAINED_DEF_NAME = "VREH_Unconstrained";
	
	// Combat Extended's private factor for a suppressed pawn crouch-walking
	private const string CROUCH_WALK_FACTOR_NAME = "CrouchWalkFactor";
	
	//// References and State
	
	private static GeneDef? unconstrained;
	private static float crouchWalkFactor = 1f;
	private static string explanationLine = "";
	private static bool hasApplied;
	
	// Looked up through the mod list rather than ModsConfig, which misses a Workshop copy
	// that RimWorld renamed because a local copy of the same mod is also installed
	public static bool IsHussarModActive => ModLister.GetActiveModWithIdentifier(HUSSAR_MOD_ID, ignorePostfix: true) != null;
	
	//// Private Functions
	
	private static bool IsCrouchWalking(Thing thing)
	{
		return thing.TryGetComp<CompSuppressable>()?.IsCrouchWalking ?? false;
	}
	
	//// Public API
	
	/// <summary>Whether the thing is a pawn whose Unconstrained gene is active.</summary>
	public static bool IsUnconstrained(Thing thing)
	{
		return unconstrained != null && thing is Pawn pawn && pawn.genes != null && pawn.genes.HasActiveGene(unconstrained);
	}
	
	/// <summary>
	/// Combat Extended's move speed factor with the carried weight left out, so only the
	/// crouch-walk slowdown of a suppressed pawn remains.
	/// </summary>
	public static float MoveSpeedFactorFor(Thing thing)
	{
		return IsCrouchWalking(thing) ? crouchWalkFactor : 1f;
	}
	
	/// <summary>The line for the move speed breakdown, translated once at startup.</summary>
	public static string ExplanationLine => explanationLine;
	
	public static void Apply()
	{
		if (hasApplied || !IsHussarModActive)
		{
			return;
		}
		hasApplied = true;
		
		// Read Combat Extended's crouch-walk factor rather than repeating it. Without it the
		// feature stays off, since a guess could make a suppressed pawn faster than intended.
		// Only a constant has a raw value: asking a field that became a plain one throws.
		FieldInfo? crouchWalkField = AccessTools.Field(typeof(StatWorker_MoveSpeed), CROUCH_WALK_FACTOR_NAME);
		if (crouchWalkField == null || !crouchWalkField.IsLiteral || crouchWalkField.GetRawConstantValue() is not float factor)
		{
			Log.Warning("[Locked & Loaded] Combat Extended's move speed has no constant " + CROUCH_WALK_FACTOR_NAME + ". Unconstrained pawns keep the carried weight penalty.");
			return;
		}
		crouchWalkFactor = factor;
		
		// Find the gene last: it is what switches the patches on
		unconstrained = DefDatabase<GeneDef>.GetNamedSilentFail(UNCONSTRAINED_DEF_NAME);
		if (unconstrained == null)
		{
			Log.Warning("[Locked & Loaded] Vanilla Races Expanded - Hussar is active but has no " + UNCONSTRAINED_DEF_NAME + ". Unconstrained pawns keep the carried weight penalty.");
			return;
		}
		
		explanationLine = "LAL_UnconstrainedCarriedWeight".Translate(unconstrained.LabelCap);
		
		Log.Message("[Locked & Loaded] Pawns with the " + unconstrained.label + " gene ignore Combat Extended's carried weight penalty to move speed.");
	}
}
