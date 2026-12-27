# Empty Hand Crash Fix

Stops two crashes: putting your last metal tool or tool head on a pile beside water, and clicking a meal with certain
items when A Culinary Artillery is installed. For Vintage Story 1.22.8.

## Crash 1: the last tool beside water

Sneak-click a metal tool or tool head onto a pile that is already on the ground. If it was the last one in your hand and
there is water at or right beside that spot, the game goes on to check how hot the item in your now empty hand is, and
closes with:

```
System.NullReferenceException
   at Vintagestory.GameContent.CollectibleBehaviorQuenchable.AfterGetTemperature
   at Vintagestory.API.Common.CollectibleObject.GetTemperature
   at Vintagestory.API.Common.CollectibleObject.OnHeldInteractStart
```

Crash reports may also name XSkills or other mods that hook the same code. They do not cause it.

With no item there is nothing to quench or temper, so that check is skipped. Hot tools, quenching and tempering work as
before.

## Crash 2: clicking a meal with an animal cage (A Culinary Artillery 2.0.0-dev.34)

Click a bowl, crock or pot with an item that has no attributes in its file, such as an animal cage, and the game closes
with:

```
System.NullReferenceException
   at ACulinaryArtillery.CollectibleObjectSeasoningPatch.AddMealSeasoningInventoryQuantity
   at Vintagestory.API.Common.CollectibleObject.GetMergableQuantity
```

An item without attributes cannot be a seasoning, so the seasoning lookup now skips it. Real seasonings work as before.
Without A Culinary Artillery this part does nothing.

## Installation

Put the ZIP, without extracting it, in the `Mods` folder and restart. The crash happens on the player's side, so on a
server every player needs it; the game gives it to them when they join.

## Tests

`VINTAGE_STORY=<game folder> dotnet run --project tests` causes the first crash in the game's own code, installs
the fix and checks that it is gone. `VINTAGE_STORY=<game folder> dotnet run --project tests/seasoning -- <ACulinaryArtillery.dll>`
does the same for the second.

MIT licence. Made 100% with AI.
