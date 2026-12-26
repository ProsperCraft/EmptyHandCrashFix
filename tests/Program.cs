using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using EmptyHandTemperatureFix;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent;

string game = Environment.GetEnvironmentVariable("VINTAGE_STORY"), xskills = args.FirstOrDefault(); int bad = 0;
AssemblyLoadContext.Default.Resolving += (c, n) => new[] { game, game + "/Lib", game + "/Mods", Path.GetDirectoryName(xskills) ?? "" }.Select(d => Path.Combine(d, n.Name + ".dll")).Where(File.Exists).Select(c.LoadFromAssemblyPath).FirstOrDefault();
void Check(string what, bool ok) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }

var q = new CollectibleBehaviorQuenchable(new Item());
var field = AccessTools.Field(typeof(CollectibleBehaviorQuenchable), "metalProps"); var metal = RuntimeHelpers.GetUninitializedObject(field.FieldType);
foreach (var (n, v) in new[] { ("quenchMinTemp", 750), ("quenchMaxTemp", 1100), ("temperMinTemp", 200), ("temperMaxTemp", 600), ("settledTemperature", 50) }) { var f = AccessTools.Field(field.FieldType, n); f.SetValue(metal, Convert.ChangeType(v, f.FieldType)); }
field.SetValue(q, metal);
string Ask(ItemStack s) { try { var h = EnumHandling.PassThrough; q.AfterGetTemperature(null, s, 20, ref h); return "fine"; } catch (Exception e) { return e.GetType().Name; } }

Check("without the fix an empty hand crashes the game: " + Ask(null), Ask(null) == "NullReferenceException");
if (xskills != null) // optional: path to xskills.dll, to test together with XSkills' own patch
{
    var patch = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(xskills)).GetType("XSkills.CollectibleBehaviorQuenchable_AfterGetTemperature_QualityPatch", true);
    new Harmony("XSkillsPatch").CreateClassProcessor(patch).Patch();
    Check("with XSkills it still crashes: " + Ask(null), Ask(null) == "NullReferenceException");
}
var mine = new Harmony(Guard.HarmonyId); Guard.Install(mine);
Check("with the fix nothing happens: " + Ask(null), Ask(null) == "fine"); Check("and it was counted", Guard.Skipped == 2);
var stack = new ItemStack { StackSize = 1, Attributes = new TreeAttribute() };
Check("a settled tool is left alone", Ask(stack) == "fine" && Guard.Skipped == 2 && !stack.Attributes.HasAttribute("metalworkingstate"));
// A real item still reaches the game's own code: a tool that is cooling down asks for the calendar, which this test does not have.
stack.Attributes.SetString("metalworkingstate", "quench");
Check("a tool that is being quenched still goes through the game's code", Ask(stack) == "NullReferenceException" && Guard.Skipped == 2);
mine.UnpatchAll(Guard.HarmonyId); Check("unloading takes only this fix out", Ask(null) == "NullReferenceException" && (xskills == null || Harmony.GetPatchInfo(Guard.Target).Owners.SequenceEqual(new[] { "XSkillsPatch" })));
Console.WriteLine(bad == 0 ? "all passed" : bad + " FAILED"); return bad;
