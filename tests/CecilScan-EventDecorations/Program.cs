using Mono.Cecil; using Mono.Cecil.Cil;
var managed = GamePaths.Managed;
var res = new DefaultAssemblyResolver(); res.AddSearchDirectory(managed); res.AddSearchDirectory(GamePaths.BepInExCore);
var rp = new ReaderParameters { AssemblyResolver = res };
var repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..")); // tests/X/bin/Release/net8.0 -> repo root
var mod = ModuleDefinition.ReadModule(Path.Combine(repo, "src", "GK2EventDecorations", "bin", "Release", "netstandard2.1", "GK2EventDecorations.dll"), rp);
var game = ModuleDefinition.ReadModule(managed + "Assembly-CSharp.dll", rp);
Console.WriteLine("Game MVID " + game.Mvid);
int fails = 0, ok = 0;
var gameScopes = new HashSet<string> { "Assembly-CSharp", "LazyBearTechnology", "AstarPathfindingProject" };
var seen = new HashSet<string>();
foreach (var t in mod.GetTypes()) foreach (var m in t.Methods.Where(m => m.HasBody)) foreach (var ins in m.Body.Instructions) {
  if (ins.Operand is MemberReference mr && !(mr is TypeReference) && mr.DeclaringType != null && !(mr.DeclaringType is ArrayType) && gameScopes.Contains(mr.DeclaringType.Scope.Name)) {
    if (!seen.Add(mr.FullName)) continue;
    IMemberDefinition d = null;
    try { d = mr is MethodReference meth ? meth.Resolve() : mr is FieldReference f ? f.Resolve() : null; } catch {}
    if (d == null) { Console.WriteLine("FAIL unresolved: " + mr.FullName); fails++; } else ok++;
  }
}
Console.WriteLine($"IL references into game assemblies: {ok} resolved, {fails} unresolved");
void Check(bool good, string what) { Console.WriteLine((good ? "PASS " : "FAIL ") + what); if (!good) fails++; }

// The gate: both overloads, static bool, the second taking the date (docs/seasonal-events.md).
var dates = game.GetType("TemporaryEventDates");
Check(dates != null, "type TemporaryEventDates");
foreach (string gateName in new[] { "IsHalloweenEvent", "IsChristmasEvent" }) // Christmas since game 1.014
{
  var gates = dates?.Methods.Where(x => x.Name == gateName).ToList() ?? new List<MethodDefinition>();
  Check(gates.Count == 2 && gates.All(g => g.IsStatic && g.ReturnType.FullName == "System.Boolean"), $"TemporaryEventDates.{gateName}: {gates.Count} static bool overloads");
  Check(gates.Any(g => g.Parameters.Count == 0), gateName + "()");
  Check(gates.Any(g => g.Parameters.Count == 1 && g.Parameters[0].ParameterType.FullName == "System.DateTime"), gateName + "(DateTime)");
}
// the game's own events switch (game 1.014), which the plain gates ask and the in-game tests hold
Check(dates?.Methods.Any(x => x.Name == "AreEventsEnabled" && x.IsStatic && x.Parameters.Count == 0) == true && dates?.Methods.Any(x => x.Name == "NotifyEventStateChanged" && x.IsStatic && x.Parameters.Count == 0) == true,
  "TemporaryEventDates.AreEventsEnabled() and NotifyEventStateChanged() (the game's switch, and its notice the mod sends after a setting changes)");
// the switch itself, which the options window's button turns back on as the game's own row does (2026-12-19): the value on
// the game's settings object, then its apply (the game's settings file saved, NotifyEventStateChanged); the in-game test of
// the button holds SaveSystem.SaveGameSettings so the game's file is never written by a test
var gameSettings = game.GetType("GameSettings");
Check(gameSettings?.Fields.Any(f => f.Name == "temporaryEventsEnabled" && f.IsPublic && !f.IsStatic && f.FieldType.FullName == "System.Boolean") == true,
  "GameSettings.temporaryEventsEnabled: a public bool field (the game's events switch)");
Check(gameSettings?.Properties.Any(p => p.Name == "Instance" && p.GetMethod != null && p.GetMethod.IsStatic && p.PropertyType.FullName == "GameSettings") == true,
  "GameSettings.Instance: static");
var apply = gameSettings?.Methods.FirstOrDefault(x => x.Name == "ApplyTemporaryEventsSettings");
Check(apply != null && !apply.IsStatic && apply.IsPublic && apply.Parameters.Count == 1 && apply.Parameters[0].ParameterType.FullName == "System.Boolean"
  && apply.Body.Instructions.Any(i => i.Operand is MethodReference mr && mr.Name == "SaveGameSettings" && mr.DeclaringType.Name == "SaveSystem")
  && apply.Body.Instructions.Any(i => i.Operand is MethodReference mr && mr.Name == "NotifyEventStateChanged" && mr.DeclaringType.Name == "TemporaryEventDates"),
  "GameSettings.ApplyTemporaryEventsSettings(bool): saves through SaveSystem.SaveGameSettings and calls TemporaryEventDates.NotifyEventStateChanged");
Check(game.GetType("SaveSystem")?.Methods.Any(x => x.Name == "SaveGameSettings" && x.IsStatic && x.Parameters.Count == 0 && x.HasBody) == true,
  "SaveSystem.SaveGameSettings(): static, no parameters (held by the in-game test of the button)");
// the game's Settings row for the switch: shown only while IsAnyEventDate(), set by its value and the apply (what the button does)
var settingsWindow = game.GetType("UIGameSettingsWindow");
var rowCode = settingsWindow?.Methods.Where(x => x.HasBody).SelectMany(x => x.Body.Instructions).ToList() ?? new List<Instruction>();
foreach (var nested in settingsWindow?.NestedTypes ?? new Mono.Collections.Generic.Collection<TypeDefinition>())
  foreach (var nm in nested.Methods.Where(x => x.HasBody)) rowCode.AddRange(nm.Body.Instructions);
Check(rowCode.Any(i => i.Operand is MethodReference mr && mr.Name == "IsAnyEventDate") && rowCode.Any(i => i.Operand is MethodReference mr && mr.Name == "ApplyTemporaryEventsSettings")
  && rowCode.Any(i => i.Operand is FieldReference fr && fr.Name == "temporaryEventsEnabled" && i.OpCode == OpCodes.Stfld),
  "UIGameSettingsWindow: its events row shows by IsAnyEventDate() and sets temporaryEventsEnabled, then ApplyTemporaryEventsSettings (the button does the same)");

// Every event gate the game has. A new one is not a failure (the mod gives it a Mode row by itself), but its content
// should be looked at: tools/game-bundles.py, docs/seasonal-events.md "On a game update".
var events = dates?.Methods.Where(x => x.IsStatic && x.IsPublic && x.ReturnType.FullName == "System.Boolean" && x.Name.StartsWith("Is") && x.Name.EndsWith("Event") && x.Name.Length > 7)
  .Select(x => x.Name.Substring(2, x.Name.Length - 7)).Distinct().OrderBy(x => x).ToList() ?? new List<string>();
Console.WriteLine("INFO events in the game: " + string.Join(", ", events));
foreach (var e in events.Where(e => e != "Halloween" && e != "Christmas")) Console.WriteLine("NOTE new event " + e + ": the mod leaves it to the game (no switch, named in the log); read its content, then add its options in a new version");

// The pieces' own targets: the decorations' condition and the head table.
foreach (string condName in new[] { "HalloweenConditionalLoadContentPart", "ChristmasConditionalLoadContentPart" })
{
  var cond = game.GetType(condName);
  var shouldLoad = cond?.Methods.Where(x => x.Name == "ShouldLoad").ToList() ?? new List<MethodDefinition>();
  Check(shouldLoad.Count == 1 && shouldLoad[0].Parameters.Count == 0 && shouldLoad[0].ReturnType.FullName == "System.Boolean" && shouldLoad[0].HasBody,
    condName + ".ShouldLoad(): one bool method with a body");
}
// the heads (game 1.014): one Resolve for both events' tables, each table an EventHeadSkinOverride<T> (ReplaceHead; the
// lookupFailed flag the offline truth table reads); both tables' types there
var heads = game.GetType("TemporaryEventHeadSkinOverride");
var resolve = heads?.Methods.Where(x => x.Name == "Resolve").ToList() ?? new List<MethodDefinition>();
Check(resolve.Count == 1 && resolve[0].IsStatic && resolve[0].Parameters.Count == 1 && resolve[0].Parameters[0].ParameterType.FullName == "System.Int32",
  "TemporaryEventHeadSkinOverride.Resolve(int): one static method");
var tableBase = game.GetType("EventHeadSkinOverride`1");
Check(tableBase?.Methods.Any(x => x.Name == "ReplaceHead" && x.IsStatic && x.IsPublic && x.Parameters.Count == 1) == true && tableBase?.Fields.Any(f => f.Name == "lookupFailed" && f.IsStatic) == true,
  "EventHeadSkinOverride<T>.ReplaceHead(int): public static, and its lookupFailed flag");
Check(game.GetType("HalloweenHeadSkinOverride")?.BaseType?.Name == "EventHeadSkinOverride`1" && game.GetType("ChristmasHeadSkinOverride")?.BaseType?.Name == "EventHeadSkinOverride`1",
  "HalloweenHeadSkinOverride and ChristmasHeadSkinOverride: both tables of that kind");

// Taking the decorations down / putting them up: GameSceneConfig's content methods by name (string overloads).
var config = game.GetType("GameSceneConfig");
foreach (var (name, pars) in new[] { ("TryLoadSceneDataContentByName", 2), ("TryUnloadSceneDataContent", 1), ("TryGetLoadedContent", 2) })
{
  var m = config?.Methods.FirstOrDefault(x => x.Name == name && x.IsPublic && x.Parameters.Count == pars && x.Parameters[0].ParameterType.FullName == "System.String");
  Check(m != null, $"GameSceneConfig.{name}(string{(pars == 2 ? ", out ..." : "")})");
}
var configs = game.GetType("MainGame")?.Fields.FirstOrDefault(x => x.Name == "gameSceneConfigs");
Check(configs != null && configs.IsPublic && !configs.IsStatic, "MainGame.gameSceneConfigs: public instance field");

// The ghost's check: the load event and the walk flag.
var mainGame = game.GetType("MainGame");
var started = mainGame?.Fields.FirstOrDefault(x => x.Name == "OnGameStarted");
Check(started != null && started.IsStatic && started.IsPublic && started.FieldType.FullName == "System.Action", "MainGame.OnGameStarted: public static Action");
var moving = game.GetType("MovementComponent")?.Properties.FirstOrDefault(x => x.Name == "IsMoving");
Check(moving != null && moving.PropertyType.FullName == "System.Boolean", "MovementComponent.IsMoving");

// The framework-integration checks (patch list, Unity message names, GK2.Framework isolation) are in
// tests/FrameworkScan, shared by every integrated mod.

Console.WriteLine(fails == 0 ? "ALL PASS" : "FAILURES: " + fails);
return fails;
