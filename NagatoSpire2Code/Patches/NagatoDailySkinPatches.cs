using HarmonyLib;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Nodes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

#if STS2_111
namespace NagatoSpire2.NagatoSpire2Code.Patches;
#else
namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;
#endif

public sealed class NagatoDailySkinSetupPatch : IPatchMethod
{
    [ThreadStatic]
    private static StartRunLobby? _setupLobby;
    internal static StartRunLobby? SetupLobby => _setupLobby;

    public static string PatchId => "nagato_daily_skin_setup";
    public static string Description => "Preserve Nagato outfits while the official daily setup rolls characters";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NDailyRunScreen), "SetupLobbyParams", [typeof(StartRunLobby)])];

    [HarmonyPrefix]
    public static void Prefix(NDailyRunScreen __instance, StartRunLobby lobby, out StartRunLobby? __state)
    {
        __state = _setupLobby;
        _setupLobby = lobby;
        NagatoSkinSelectPanelController.BeginSelection(__instance);
    }

    [HarmonyFinalizer]
    public static void Finalizer(StartRunLobby? __state) => _setupLobby = __state;

    internal static CharacterModel ResolveSkin(CharacterModel rolled, CharacterModel? current)
    {
        if (rolled is not NagatoCharacter { CurrentSkin: NagatoSkin.Default } nagato)
            return rolled;
        return current is NagatoCharacter selected ? selected :
            NagatoSkinSelectPanel.ResolvePreferredSkin(NagatoConfigPage.LastPlayedSkinBinding.Read(), nagato);
    }
}

public sealed class NagatoDailySkinPanelPatch : IPatchMethod
{
    public static string PatchId => "nagato_daily_skin_panel";
    public static string Description => "Display the local daily player's synchronized Nagato outfit selector";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NDailyRunScreen), "InitializeDisplay", Type.EmptyTypes),
        new(typeof(NDailyRunScreen), nameof(NDailyRunScreen.PlayerChanged))
    ];

    [HarmonyPostfix]
    public static void Postfix(NDailyRunScreen __instance, StartRunLobby? ____lobby) =>
        NagatoSkinSelectPanelController.Refresh(__instance, ____lobby);
}

public sealed class NagatoDailySkinAscensionPatch : IPatchMethod
{
    public static string PatchId => "nagato_daily_skin_ascension";
    public static string Description => "Keep the daily challenge's assigned ascension when selecting a Nagato outfit";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
#if STS2_111
        [new(typeof(StartRunLobby), "SetSingleplayerAscensionAfterCharacterChanged", [typeof(ModelId)])];
#else
        [new(typeof(StartRunLobby), "SetSingleplayerAscensionAfterCharacterChanged", [typeof(ModelId), typeof(bool)])];
#endif

    [HarmonyPrefix]
    public static bool Prefix(StartRunLobby __instance) =>
        __instance.GameMode != GameMode.Daily || __instance.LocalPlayer.character is not NagatoCharacter;
}

public sealed class NagatoDailySaveSkinPatch : IPatchMethod
{
    public static string PatchId => "nagato_daily_save_skin";
    public static string Description => "Remember the local Nagato outfit when a daily run begins";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NDailyRunScreen), nameof(NDailyRunScreen.BeginRun))];

    [HarmonyPrefix]
    public static void Prefix(StartRunLobby? ____lobby)
    {
        if (____lobby?.LocalPlayer.character is NagatoCharacter skin)
            NagatoSavePreferredSkinPatch.RememberSkin(skin, skin);
    }
}

public sealed class NagatoSkinModifierCharactersPatch : IPatchMethod
{
    public static string PatchId => "nagato_skin_modifier_characters";
    public static string Description => "Treat Nagato outfits as one character when rolling daily and custom modifiers";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ModifierModel), nameof(ModifierModel.Pick2Good1Bad))];

    [HarmonyPrefix]
    public static void Prefix(ref IEnumerable<CharacterModel> excludedCharacters) =>
        excludedCharacters = excludedCharacters.Select(character => character is NagatoSkinVariant
            ? ModelDb.Character<NagatoCharacter>() : character).ToArray();
}
