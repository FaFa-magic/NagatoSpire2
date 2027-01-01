using System.Reflection;
using System.Runtime.Loader;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace NagatoSpire2.Launcher;

[ModInitializer(nameof(Initialize))]
public static class Bootstrap
{
	private const string ModId = "NagatoSpire2";
	private const string Implementation = ModId + ".Impl";

	public static void Initialize()
	{
		var launcher = typeof(Bootstrap).Assembly;
		var game = ReleaseInfoManager.Instance.SemVer;
		Assembly implementation = game switch
		{
			{ Major: 0, Minor: 111 } => AssemblyLoadContext.GetLoadContext(launcher)!.LoadFromAssemblyPath(
				Path.Combine(Path.GetDirectoryName(launcher.Location)!, ModId + ".111.dll")),
			{ Major: 0, Minor: 115 } => ModManager.Mods.Where(mod => mod.manifest?.id == ModId)
				.SelectMany(mod => mod.assemblies).SingleOrDefault(assembly => assembly.GetName().Name == Implementation)
				?? throw new InvalidOperationException($"[{ModId}] Missing {Implementation}.dll in extra_dlls."),
			_ => throw new NotSupportedException($"[{ModId}] Expected game 0.111.x or 0.115.x, found {game}.")
		};
		var name = implementation.GetName();
		var entry = implementation.GetType("NagatoSpire2.NagatoSpire2Code.MainFile", throwOnError: true)!;
		if (name.Name != Implementation || name.Version != launcher.GetName().Version ||
		    !Equals(entry.GetField("GameMinor")?.GetRawConstantValue(), (int)game.Minor))
			throw new InvalidOperationException($"[{ModId}] Implementation mismatch for game {game}.");

		if (game.Minor == 111)
			ModManager.AssociateAssemblyWithMod(ModId, implementation);
		Log.Info($"[{ModId}] Game {game}, using {Path.GetFileName(implementation.Location)}.");
		var initialize = entry.GetMethod(nameof(Initialize), BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
			?? throw new MissingMethodException(entry.FullName, nameof(Initialize));
		initialize.CreateDelegate<Action>()();
	}
}
