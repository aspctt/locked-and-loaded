# Locked & Loaded
- - -

## Description

A Combat Extended overhaul built around Combat Extended's caliber-specific ammo: a tighter ammo economy, fixes for Combat Extended and balance changes across weapons, armour and gear.

Work in progress. The feature list will be filled in as features land.

## What it does

* **Ammo recipes**: every ammo recipe makes half of Combat Extended's batch, costs about 30% more per round and needs propellant: chemfuel, or FSX for charged ammo. Small calibers also take more work per round. Calibers from other mods are covered.
* **Stack limits**: ammo stacks to 40% of Combat Extended's limit.
* **FSX refining**: a single bill and a bulk bill at the biofuel refinery (12 chemfuel per FSX) and the drug lab (14 chemfuel per FSX).
* **Ammo smelting**: bills at the electric smelter (and the fueled smelter of Vanilla Furniture Expanded - Production) that turn one crafting batch of ammo back into half of what it cost to make. There is one bill each for small arms, heavy cartridges, shells and grenades, and rockets, plus one that scraps single-use rocket launchers. Nothing is ticked on a new bill.
* **Primitive ammo**: bigger and cheaper arrow batches, re-tipping steel arrows into venom or flame arrows, cheaper steel sling bullets, stone sling bullets from blocks, cheaper musket balls and blunderbuss shot that need propellant, bigger mortar grenade batches, and smaller flare batches that use FSX.
* **Laser charge packs**: one pack is a full charge for any laser weapon. A reload uses exactly one pack, a partly used charge is lost when unloaded, and pawns carry a few packs instead of hundreds.
* **Loadouts**: only loose rounds count toward a loadout, not the ones loaded in carried guns.
* **Oversized stacks**: ammo stacks over a lowered stack limit are split into extra stacks on load instead of being cut down.
* **Stuck projectiles**: a Combat Extended projectile that hangs in mid-air is removed after about three seconds.
* **Flamethrowers**: flame streams arc down within one and a half times the range of the weapon that fires them, instead of flying several times past it. The Vanilla Weapons Expanded flamethrower has less recoil.
* **Quiver**: with Vanilla Apparel Expanded - Accessories, wearing a quiver halves the aiming time of neolithic and medieval bows and crossbows.
* **Mech gestation**: mechs need half again as many industrial components, and at least one, so light mechs need one too. Mechs behind high mechtech also need an advanced component. Those that would end up at 12 or more industrial components need 4 fewer. Recipes that already take advanced components stay as they are, and mechs from other mods are covered.
* **Arrows**: streamlined and great arrows have a quarter more sharp armor penetration.
* **Spear**: counts as one-handed, so it can be used with a shield.
* **Helmets**: recon, marine and cataphract helmets, Combat Extended's plate helmet and Vanilla Factions Expanded - Empire's deserter and janissary helmets leave room for a balaclava underneath. With Combat Extended Armors, janissaries always wear one.
* **Light plate armor** (Vanilla Armour Expanded): worn on the outer layer only, over a shirt and a vest.
* **Surgical mask** (Vanilla Apparel Expanded): covers the whole head and fits under hats and simple helmets. Generated pawns never wear it.
* **Grenade belts** (Vanilla Weapons Expanded - Grenades): throw to 14 cells instead of 10.
* **Tribal gunners**: with Vanilla Factions Expanded - Medieval 2, thunderers carry a musket or a flintlock, with more weapon money and magazines. With Vanilla Weapons Expanded - Makeshift, tribes also field machinists with makeshift guns, as often as thunderers, and the makeshift LMG is lighter and less bulky.
* **Unconstrained** (Vanilla Races Expanded - Hussar): the gene also lifts Combat Extended's carried weight penalty to move speed, and the move speed breakdown says so.
* **Weapon names**: the Vanilla Weapons Expanded SMG, light SMG and carbine become the MP5K, UZI and AUG.

## Requirements

* RimWorld 1.7. Older versions are not supported.
* [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) (`brrainz.harmony`)
* [Combat Extended](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044) (`CETeam.CombatExtended`)

Load this mod after them.

## Installation

Copy the `Mod` folder into your RimWorld `Mods` folder and rename it (e.g. `.../steamapps/common/RimWorld/Mods/locked-and-loaded`), then enable it in the in-game mod list below its dependencies.

**REMOVE ANY OLD VERSIONS BEFORE INSTALLING.**

## Building

`dotnet build src/LockedAndLoaded.csproj -c Release`, output to `Mod/1.7/Assemblies`.

Point the build at your installs with `-p:RimWorldDir=...`, `-p:HarmonyDir=...` and `-p:CombatExtendedDir=...`. It needs a Combat Extended build for RimWorld 1.7. Until the Workshop version is one, use the [development snapshot](https://github.com/CombatExtended-Continued/CombatExtended#development-version).

## Licensing

* [GNU General Public License, version 3 or (at your option) any later version](https://www.gnu.org/licenses/gpl-3.0.en.html) (GPLv3-or-later). See [LICENSE](./LICENSE).
	+ You are free to:
		- Use : run the program for any purpose.
		- Study & modify : access the source code and change it to suit your needs.
		- Share : redistribute copies, with or without changes.
	+ Under the following terms:
		- Copyleft : any distributed derivative work must also be licensed under the GPLv3, and its complete corresponding source code must be made available.
		- License and copyright notice : you must retain this license, the copyright notice, and a statement of any changes made.
		- No additional restrictions : you may not impose further legal terms or technological measures that restrict the freedoms this license grants.

Please note the copyrights and trademarks in [NOTICE](./NOTICE).

## Credits

### Core Team

* aspctt: programming, project lead

### Dependencies and tools

* Andreas Pardeike (brrainz): Harmony runtime patching library: [github](https://github.com/pardeike/Harmony)
* The Combat Extended team: Combat Extended

### Acknowledgements

* Ludeon Studios: for RimWorld and its modding support.
