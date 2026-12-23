# GK Item Chest (Graveyard Keeper mod)

A BepInEx 5 plugin that adds a chest slot to the right of the hotbar. Click it to open a window with every item in the game, in the game's own window style:

| Control | What it does |
|---|---|
| Click the chest slot | Opens / closes the Item Chest |
| Tabs | All, Building, Gathered, Food, Alchemy, Graves & Bodies, Books & Paper, Tools & Gear, Fishing, Other |
| Search box | Filters by item name |
| Amount buttons | 1, 5, 10, 25, 50 or 100 per click |
| Left-click an item | Adds the chosen amount to your inventory |
| Right-click an item | Adds a full stack |
| Esc | Closes the window |

Items that don't fit in your inventory are dropped at your feet. Big items you carry overhead (crates, logs, ...) are always dropped at your feet, up to 5 per click, because the game never shows them in the inventory. Any already hidden in your inventory are dropped too, which frees their slots. Gold stars on a cell mark the item's quality variant.

In crafting, cooking and building menus, click an ingredient to get it without opening the chest:

- A click adds what the recipe is short of, for the amount you picked. If you already have enough, it adds that much again.
- Big items go to a stockpile in the same area, if there is room.
- Nothing is dropped: with a full bag you get what fits.
- For recipes with star quality, open the recipe and pick the star with the arrows first. With enough in stock, a click there opens the game's own picker as before.
- Mouse only; a controller works as in the plain game.

The window borrows the game's own art and pixel fonts at runtime; nothing from the game is included in this repository.

The Fishing tab lists lures and bait first, then rods and fish. The steel lure and the lure with a gem are in the game with their own fishing odds, but the game never gives them out; here you can. Bait has to be in your main inventory, not inside a bag, to show up when you fish.

Refugee Happiness (Game of Crone) can be used from your bag: right-click it and pick Use. It adds as much of the stack as the camp has room for (Camp Quality is the limit) and the rest stays in your bag.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into the Graveyard Keeper folder and run the game once.
2. Build with `dotnet build -c Release` (set `GameDir` if your game isn't in the default Steam folder). The build copies `GKItemChest.dll` into `BepInEx\plugins\GKItemChest`.

## Settings

`BepInEx\config\gkitemchest.chest.cfg`: `General.ClickIngredients` (default on) turns clicking ingredients in menus on or off. `Debug.DumpItems` writes every item id, type and tab to `BepInEx\item_chest_items.txt`.
