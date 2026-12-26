# Empty Hand Crash Fix

Stops the game from crashing when you put your last metal tool or tool head on a pile beside water. For Vintage Story
1.22.7 and 1.22.8.

## The crash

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

## The fix

With no item there is nothing to quench or temper, so that check is skipped. Hot tools, quenching and tempering work as
before.

## Installation

Put the ZIP, without extracting it, in the `Mods` folder and restart. The crash happens on the player's side, so on a
server every player needs it; the game gives it to them when they join.

## Tests

`VINTAGE_STORY=<game folder> dotnet run --project tests` causes the crash in the game's own code, installs the fix and
checks that it is gone.

MIT licence. Made 100% with AI.
