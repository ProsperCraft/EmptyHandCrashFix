using System.Reflection;
using System.Runtime.Loader;
using EmptyHandTemperatureFix;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

string game = Environment.GetEnvironmentVariable("VINTAGE_STORY"), dll = Path.GetFullPath(args[0]); int bad = 0;
AssemblyLoadContext.Default.Resolving += (c, n) => new[] { game, game + "/Lib", game + "/Mods", Path.GetDirectoryName(dll) }.Select(d => Path.Combine(d, n.Name + ".dll")).Where(File.Exists).Select(c.LoadFromAssemblyPath).FirstOrDefault();
void Check(string what, bool ok) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }
return Run();

int Run()
{
    var none = new Harmony("none"); Check("without A Culinary Artillery nothing is patched", !SeasoningGuard.Install(none));
    var aca = AssemblyLoadContext.Default.LoadFromAssemblyPath(dll);
    var cage = new Block { BlockId = 1, Code = new AssetLocation("animalcages:mediumanimalcage") };
    var salt = new Item(2) { Code = new AssetLocation("test:salt"), Attributes = new JsonObject(JToken.Parse("{\"seasoningProps\":{\"portionSize\":1}}")) };
    var plain = new Item(3) { Code = new AssetLocation("test:plain"), Attributes = new JsonObject(JToken.Parse("{}")) };
    World.Blocks[1] = cage; World.Items[2] = salt; World.Items[3] = plain;
    var world = DispatchProxy.Create<IWorldAccessor, World>(); Api.Of = world; var api = DispatchProxy.Create<ICoreAPI, Api>();
    ItemStack Stack(CollectibleObject c) => new(c, 1) { Attributes = new TreeAttribute() };
    var meal = new BlockMeal { BlockId = 4 }; var bowl = Stack(meal); bowl.Attributes.SetFloat("quantityServings", 1); bowl.Attributes.SetString("recipeCode", "meatystew");
    // Every entry point that asks how much of one stack fits on another.
    var asks = new List<(string, System.Func<ItemStack, (string, int)>)>();
    foreach (var name in new[] { "AddMealSeasoningInventoryQuantity", "AddSeasoningInventoryQuantity" })
        foreach (var m in aca.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public)).Where(m => m.Name == name))
            asks.Add((m.DeclaringType.Name, s =>
            {
                object self = m.GetParameters()[0].ParameterType.IsInstanceOfType(meal) ? meal : new BlockCookedContainer();
                object[] a = { self, -1, api, bowl, s, (EnumMergePriority)1 };
                try { bool goOn = (bool)m.Invoke(null, a); return (goOn ? "game decides" : "seasoning", (int)a[1]); }
                catch (TargetInvocationException e) { return (e.InnerException.GetType().Name, -1); }
            }));
    Check("both entry points were found: " + asks.Count, asks.Count == 2);
    var before = asks.Select(a => (salt: a.Item2(Stack(salt)), plain: a.Item2(Stack(plain)))).ToArray();
    foreach (var (n, ask) in asks) Check(n + " crashes on a cage: " + ask(Stack(cage)).Item1, ask(Stack(cage)).Item1 == "NullReferenceException");
    Check("salt is a seasoning before the fix", before[0].salt == ("seasoning", 1));
    var mine = new Harmony(Guard.HarmonyId); Check("the fix goes in", SeasoningGuard.Install(mine));
    foreach (var (n, ask) in asks) Check(n + " with the fix: " + ask(Stack(cage)).Item1, ask(Stack(cage)).Item1 == "game decides");
    Check("seasonings and ordinary items are treated as before", asks.Select(a => (a.Item2(Stack(salt)), a.Item2(Stack(plain)))).SequenceEqual(before));
    // The runtime recompiles busy code after a while and may then skip small functions: the fix must survive that.
    for (int round = 0; round < 4; round++) { for (int i = 0; i < 40000; i++) asks[0].Item2(Stack(plain)); Thread.Sleep(250); }
    Check("still fixed after 160,000 clicks", asks.All(a => a.Item2(Stack(cage)).Item1 == "game decides"));
    var skipped = SeasoningGuard.Skipped; asks[0].Item2(Stack(salt)); Check("real seasonings are not counted as skipped", SeasoningGuard.Skipped == skipped && skipped > 0);
    mine.UnpatchAll(Guard.HarmonyId); Check("unloading takes the fix out", asks[0].Item2(Stack(cage)).Item1 == "NullReferenceException");
    Console.WriteLine(bad == 0 ? "all passed" : bad + " FAILED"); return bad;
}

public class World : DispatchProxy
{
    public static readonly Dictionary<int, Block> Blocks = new(); public static readonly Dictionary<int, Item> Items = new();
    protected override object Invoke(MethodInfo m, object[] a) => m.Name switch
    {
        "GetBlock" when a[0] is int id => Blocks.GetValueOrDefault(id),
        "GetItem" when a[0] is int id => Items.GetValueOrDefault(id),
        _ => throw new NotSupportedException(m.ToString())
    };
}
public class Api : DispatchProxy
{
    public static IWorldAccessor Of;
    protected override object Invoke(MethodInfo m, object[] a) => m.Name == "get_World" ? Of : throw new NotSupportedException(m.ToString());
}
