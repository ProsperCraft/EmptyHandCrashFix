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

/// <summary>
/// A Culinary Artillery looks for "seasoningProps" on whatever is clicked onto a meal, also on items that have no
/// attributes at all, such as an animal cage. Every such lookup starts at ContentStackForSeasoning and accepts
/// "nothing" as an answer, so an item without attributes, which can never be a seasoning, is reported as nothing.
/// </summary>
public static class SeasoningGuard
{
    static long skipped;
    public static long Skipped => Interlocked.Read(ref skipped);
    public static MethodInfo? Find() => AccessTools.Method(AccessTools.TypeByName("ACulinaryArtillery.SeasoningUtil"), "ContentStackForSeasoning", new[] { typeof(ItemStack) });

    /// <summary>False when A Culinary Artillery is missing or has no such lookup.</summary>
    public static bool Install(Harmony harmony)
    {
        var target = Find();
        if (target == null || target.ReturnType != typeof(ItemStack)) return false;
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(SeasoningGuard), nameof(OnlyWithAttributes)));
        return true;
    }

    public static void OnlyWithAttributes(ref ItemStack? __result)
    {
        if (__result?.Collectible is not { Attributes: null }) return;
        Interlocked.Increment(ref skipped);
        __result = null;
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
                if (users == 0) { harmony = new Harmony(Guard.HarmonyId); Guard.Install(harmony); Seasoning(api); }
                users++; counted = true; api.Logger.Notification("[Empty Hand Crash Fix] active");
            }
            catch (Exception e) { harmony?.UnpatchAll(Guard.HarmonyId); harmony = null; api.Logger.Error("[Empty Hand Crash Fix] not active: {0}", e); }
        }
    }

    static void Seasoning(ICoreAPI api)
    {
        if (!api.ModLoader.IsModEnabled("aculinaryartillery")) return;
        try { if (SeasoningGuard.Install(harmony!)) api.Logger.Notification("[Empty Hand Crash Fix] seasoning fix active"); }
        catch (Exception e) { api.Logger.Warning("[Empty Hand Crash Fix] seasoning fix not active: {0}", e.Message); }
    }

    public override void Dispose()
    {
        lock (gate) { if (!counted) return; counted = false; if (--users == 0) { harmony?.UnpatchAll(Guard.HarmonyId); harmony = null; } }
    }
}
