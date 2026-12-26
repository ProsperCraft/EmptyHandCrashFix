using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace EmptyHandTemperatureFix;

/// <summary>
/// Sneak-clicking the last tool onto an existing ground pile empties the hand, but the game does not mark the click as
/// handled. Beside water CollectibleObject.OnHeldInteractStart then asks for the temperature of the item that is gone,
/// and CollectibleBehaviorQuenchable.AfterGetTemperature reads its attributes. No item, no heat treatment: skip it.
/// </summary>
public static class Guard
{
    public const string HarmonyId = "prospercraft.emptyhandfix";
    public static readonly MethodInfo Target = AccessTools.Method(typeof(CollectibleBehaviorQuenchable), nameof(CollectibleBehaviorQuenchable.AfterGetTemperature))
        ?? throw new MissingMethodException("CollectibleBehaviorQuenchable.AfterGetTemperature");
    static long skipped;
    public static long Skipped => Interlocked.Read(ref skipped);

    public static void Install(Harmony harmony) => harmony.Patch(Target, prefix: new HarmonyMethod(typeof(Guard), nameof(HasItem)) { priority = Priority.First });

    public static bool HasItem(ItemStack? itemstack)
    {
        if (itemstack != null) return true;
        Interlocked.Increment(ref skipped);
        return false;
    }
}

public sealed class FixSystem : ModSystem
{
    static readonly object gate = new(); static int users; static Harmony? harmony; bool counted;
    public override double ExecuteOrder() => 1.1;

    // Single player runs client and server in one process: patch once, unpatch when the last side leaves.
    public override void Start(ICoreAPI api)
    {
        lock (gate)
        {
            try
            {
                if (users == 0) { harmony = new Harmony(Guard.HarmonyId); Guard.Install(harmony); }
                users++; counted = true; api.Logger.Notification("[Empty Hand Crash Fix] active");
            }
            catch (Exception e) { harmony?.UnpatchAll(Guard.HarmonyId); harmony = null; api.Logger.Error("[Empty Hand Crash Fix] not active: {0}", e); }
        }
    }

    public override void Dispose()
    {
        lock (gate) { if (!counted) return; counted = false; if (--users == 0) { harmony?.UnpatchAll(Guard.HarmonyId); harmony = null; } }
    }
}
