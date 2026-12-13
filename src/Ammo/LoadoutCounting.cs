// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 aspctt

//// Dependencies

using CombatExtended;

namespace LockedAndLoaded;

/// <summary>
/// Combat Extended counts the rounds loaded in a pawn's carried guns toward its loadout
/// and its held items, so pawns carry fewer loose rounds than the loadout asks for. Here
/// only the loose rounds in the inventory count.
///
/// Ad hoc loadouts are the exception. They work out their own numbers in whole magazines,
/// the loaded one included, and they read the loaded ammo to know which type to fetch.
/// They keep CE's counting.
/// </summary>
public static class LoadoutCounting
{
	//// Public API
	
	/// <summary>The loaded rounds of a carried gun that count toward the holder's loadout.</summary>
	public static int CountedLoadedRounds(CompAmmoUser gun)
	{
		Loadout? loadout = gun.Holder?.GetLoadout();
		if (loadout == null || !loadout.adHoc)
		{
			return 0;
		}
		
		// A loaded laser weapon holds one charge pack, however many shots that is
		return LaserChargePacks.LoadedAmmoItems(gun);
	}
}
