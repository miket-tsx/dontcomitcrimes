# Don't Commit Crimes

A Stardew Valley 1.6 SMAPI mod about petty crime, bad decisions, and a raccoon who knows a guy.

Pick pockets, shoplift seeds from Pierre, break into homes after dark, lift furniture, rob the old grave, hide the loot on your farm, sell it to a dealer in a hollow bush, and try to talk your way out of court. If the judge is not impressed, you can always dig out of jail with a spoon.

No Content Patcher or other framework mod is needed. All items, sprites, maps, and dialogue are included in this mod.

## Install

1. Install SMAPI 4.0 or newer for Stardew Valley 1.6.
2. Copy the `dontcomitcrimes` folder into `Stardew Valley/Mods`.
3. Start the game through SMAPI.

The release archive is `bin/Debug/net6.0/dontcomitcrimes 1.0.0.zip` (or the `dontcomitcrimes` folder after building).

## Controls

All keys can be changed in `config.json` in the mod folder. Changes apply after a restart.

| Action | Default key | When it works |
| --- | --- | --- |
| Pickpocket | `R` | Stand within about two tiles of an awake adult villager. |
| Steal / interact | `V` | Next to a glowing spot, at Pierre's seed shelf, at the jail meal tray, or at the loose stone in your cell. |
| Break in | `B` | Stand next to a locked town front door after 8:00 PM. |
| Hide goods | `H` | Near the loose floorboard in the farmhouse, or anywhere on your farm. |
| Talk / use bush | `T` | Near the trash can by Lewis's house, the hollow bush by the graveyard, or the dealer inside. |
| Black ledger | `K` | Anywhere in the world. Shows heat, stash, police status, and your record. |

## How the crime loop works

### 1. Pickpocketing

Stand next to an awake adult villager and press `R`. The timing game has three rounds: stop the hand in the green zone each time. Three clean lifts succeed; one miss means the villager notices and takes back everything stolen that you are carrying.

The purse you lift depends on the villager and how clean your timing was. Any awake NPC who can see you will also report you, even if the pickpocket succeeds.

### 2. Burglary and shoplifting

Glints mark places where something can be stolen:

- **Hidden cash** in eight homes and shops: Lewis's house, Pierre's upstairs room, Marnie's shop, Haley and Emily's house, Alex's house, Jodi's house, Pam's trailer, and the saloon.
- **Furniture and valuables** in those same buildings: chairs, sofas, TVs, a chandelier, a pool table, a butter churn, a clock, and more.
- **Town property**: a bench, a mailbox, the bulletin board, and the ice cream stand sign.
- **The old grave** by the graveyard, after 8:00 PM. Grave robbing pays well and raises heat fast.
- **Pierre's seed shelf** in the general store: stand in front of the racks and press `V` for a two-round timing game. The bundle matches the current season. During the day Pierre is alert and will catch you; at night he is asleep upstairs.

Each spot restocks after a few days (shown by its glint returning).

### 3. Breaking and entering

After 8:00 PM, stand at a locked town front door and press `B`. If no awake NPC sees you pick the lock, you slip inside. Everyone inside who is already in bed cannot see you. Anyone still awake can.

### 4. Hiding goods

Everything you steal goes into your backpack first. Get caught with it and the witness takes all of it back. Hidden goods are safe from a witness.

Hide goods in two places:

- The **loose floorboard** in the middle of the farmhouse floor (tile 5, 5). A marker appears when something is hidden there.
- **Anywhere on your farm** while standing on the farm map.

Open the stash with `H`, then click an item in your backpack to hide it, or click a hidden item to take it back. Use the buttons to move everything at once. You cannot hide goods anywhere else.

### 5. Bandit the raccoon and the dealer

Bandit lives in the trash can beside Lewis's house. Press `T` near it to ask when the dealer is coming. The dealer arrives every third night by default. On that night a note appears on the large bush by the graveyard, west of Lewis's house.

On a dealer night, stand next to that bush and press `T` to slip into the hollow bush. The dealer buys:

- Your whole hidden stash, or
- The stolen goods in your backpack.

He pays 60-80% of value depending on your history with him and Bandit. The money is not paid on the spot. It is left under your door before dawn and added to your gold at the start of the next day. Sold goods leave your stash, so the police will not find them.

### 6. Police investigation and court

Once stolen goods are hidden on your farm, gossip spreads. The next morning the police begin searching town. The morning after that they search your farm.

- If your stash is empty on the search morning, the police leave and you are safe.
- If your stash still holds goods, they seize everything and order you to court the next morning.

At court you choose a lawyer. You pay the fee up front whether you win or lose:

| Lawyer | Fee | Base win chance |
| --- | --- | --- |
| Public Defender | Free | 25% |
| Local Attorney | 600g | 45% |
| City Firm | 2200g | 65% |
| Celebrity Litigator | 6000g | 82% |

A clean record adds 5%. Prior convictions reduce the chance slightly. The result is a dice roll, so even a good lawyer can lose.

- **Acquitted:** the seized goods go back into your farm stash, and you leave with your record intact.
- **Guilty:** the judge sets a fine, jail time, or both. The amount depends on the value of the seized goods and your prior convictions. The seized goods are kept by the police.

### 7. Jail and the spoon

In jail you start each day in your cell. Press `V` at the meal tray to collect your meal. You keep the **bent spoon** in your backpack.

Stand by the loose stone in the corner and press `V` to start digging. Each dig is a two-round timing game. A successful dig moves the tunnel from 0/3 toward 3/3. You can dig up to three times per day. Each dig takes about an hour. A failed dig does not advance the tunnel. At 3/3, you crawl out behind the graveyard and your sentence ends. The spoon stays in your backpack as a keepsake.

If you do not escape, your sentence counts down each morning and you are released when it reaches zero.

## Other details

- Your farm stash is hidden, not carried. Getting caught in town only removes stolen goods from your backpack.
- Carrying stolen goods during an active investigation does not matter by itself, but every witness can see a little farther while police are in town.
- The dealer and Bandit remember meeting you. That slightly improves the dealer's rate.
- Town property, grave goods, and home valuables are story props. Taking a marker does not remove the vanilla object from the map; the spot simply rests until restock.
- This mod is written for single-player. The host owns all crime state; farmhand support is not implemented.

## Console command

`dcc_status` prints your heat, stash value, police status, court date, jail days, tunnel progress, pending payout, and record to the SMAPI console.

## Configuration (`config.json`)

```json
{
  "PickpocketKey": "R",
  "StealKey": "V",
  "BreakInKey": "B",
  "StashKey": "H",
  "TalkKey": "T",
  "LedgerKey": "K",
  "WitnessRadius": 8,
  "PickpocketMinigame": true,
  "ShowSpotMarkers": true,
  "TutorialMessages": true,
  "DealerVisitInterval": 3,
  "SearchDiscoveryChance": 1.0
}
```

- `WitnessRadius`: how far an awake NPC can notice a crime (3-14 tiles).
- `PickpocketMinigame`: turn off to resolve pickpocketing and shoplifting with a single roll.
- `ShowSpotMarkers`: show the glints over available steal spots and the note on the bush.
- `SearchDiscoveryChance`: chance the police find your stash on the search day. At 1.0 they always find it if the stash is not empty. Lower it for an easier game.

## Build from source

Requirements: .NET 6 SDK or newer, plus Stardew Valley 1.6.15 and SMAPI 4.4 installed.

```bash
dotnet build
```

The project uses `Pathoschild.Stardew.ModBuildConfig` 4.4.0. It finds the game automatically, or you can pass `-p:GamePath=/path/to/Stardew Valley`. To build without a game install, point `GamePath` at the StardewModders `mod-reference-assemblies` checkout for Stardew 1.6.15 / SMAPI 4.4.0.

## File map

```text
dontcomitcrimes/
  ModEntry.cs                 SMAPI wiring and console command
  ModConfig.cs                settings and normalization
  Framework/
    CrimeManager*.cs          state, input, witnesses, stealing, dealer, court, jail
    AssetManager.cs           custom items, maps, locations, and textures
    LootCatalog.cs            items, steal spots, lawyers, map/asset constants
    CrimeState.cs             saved per-save state
    WitnessService.cs         NPC sight checks
    CourtVerdict.cs           court result panel data
  Menus/                      SDV-style menus (pickpocket, shoplift, stash, dealer, court, tunnel, ledger, talk)
  assets/
    items.png                 24 custom item icons
    dealer.png                dealer NPC sprite sheet (4 directions, 4 frames)
    portraits.png             lawyers, judge, Bandit, dealer portraits
    maps/                     jail and hollow-bush maps and tilesheets
  manifest.json
```

## Testing status

- The mod compiles with zero warnings and zero errors against Stardew Valley 1.6.15 and SMAPI 4.4.0 reference assemblies.
- Every custom map was rendered offline and checked for tile coverage, walkable interiors, and wall borders.
- The mod has not been run inside a live Stardew Valley game in this environment. In-game flow, menu interaction, and map collision still need a play test on a machine with the game installed.
