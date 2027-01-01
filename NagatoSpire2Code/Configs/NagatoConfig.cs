using STS2RitsuLib;
using STS2RitsuLib.Data;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Configs;

public enum NagatoModelMode
{
    手部模型,
    腿部模型
}

public enum NagatoCardFrameMode
{
    卡框一,
    卡框二,
    卡框三
}

public sealed class NagatoConfig
{
    public NagatoModelMode 多人模式使用哪种模型 { get; set; } = NagatoModelMode.手部模型;
    public NagatoCardFrameMode 选用哪种卡框 { get; set; } = NagatoCardFrameMode.卡框二;
    public bool 进入第四幕 { get; set; } = true;
    public bool CustomBattleRewards { get; set; } = true;
    public bool BackyardRestSite { get; set; } = true;
    public bool NagatoEvents { get; set; } = true;
    public bool NagatoOnly { get; set; }
    public bool ShowLoadingTutorial { get; set; } = true;
    public NagatoSkin LastPlayedSkin { get; set; } = NagatoSkin.Default;
}

public static class NagatoConfigPage
{
    private const string DataKey = "NagatoConfig";
    private static readonly I18N Localization = RitsuLibFramework.CreateModLocalization(
        MainFile.ModId,
        "NagatoConfig",
        resourceFolders: ["NagatoSpire2.Settings"]);

    public static readonly ModSettingsValueBinding<NagatoConfig, NagatoModelMode> ModelModeBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.多人模式使用哪种模型,
        static (s, v) => s.多人模式使用哪种模型 = v);

    public static readonly ModSettingsValueBinding<NagatoConfig, NagatoCardFrameMode> CardFrameBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.选用哪种卡框,
        static (s, v) => s.选用哪种卡框 = v);

    public static readonly ModSettingsValueBinding<NagatoConfig, bool> FourthActBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.进入第四幕,
        static (s, v) => s.进入第四幕 = v);

    public static readonly ModSettingsValueBinding<NagatoConfig, bool> BackyardRestSiteBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.BackyardRestSite,
        static (s, v) => s.BackyardRestSite = v);

    public static readonly ModSettingsValueBinding<NagatoConfig, bool> CustomBattleRewardsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.CustomBattleRewards,
        static (s, v) => s.CustomBattleRewards = v);

    public static readonly ModSettingsValueBinding<NagatoConfig, bool> NagatoEventsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.NagatoEvents,
        static (s, v) => s.NagatoEvents = v);

    internal static readonly ModSettingsValueBinding<NagatoConfig, bool> NagatoOnlyBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.NagatoOnly,
        static (s, v) => s.NagatoOnly = v);

    internal static readonly ModSettingsValueBinding<NagatoConfig, bool> LoadingTutorialBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.ShowLoadingTutorial,
        static (s, v) => s.ShowLoadingTutorial = v);

    internal static readonly ModSettingsValueBinding<NagatoConfig, NagatoSkin> LastPlayedSkinBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.LastPlayedSkin,
        static (s, v) => s.LastPlayedSkin = v);

    public static void Register()
    {
        ModDataStore.For(MainFile.ModId).Register<NagatoConfig>(
            key: DataKey,
            fileName: "settings.json",
            scope: SaveScope.Profile,
            defaultFactory: () => new NagatoConfig(),
            autoCreateIfMissing: true);

        RitsuLibFramework.RegisterModSettings(MainFile.ModId, page => page
            .WithTitle(Text("config.page.title", "Nagato Settings"))
            .WithModDisplayName(Text("config.modDisplayName", "Nagato"))
            .WithVisibleOnHostSurfaces(
                ModSettingsHostSurface.MainMenu | ModSettingsHostSurface.RunPause)
            .AddSection("general", section => section
                .WithTitle(Text("config.section.general", "General"))
                .AddToggle("loading_tutorial", Text("config.loadingTutorial.label", "Show Nagato’s combat guide"),
                    LoadingTutorialBinding,
                    Text("config.loadingTutorial.description", "Show the comic in your next battle as Nagato. Switch this on again to reread it."))
                .AddChoice("mosaic_mode", Text("config.modelMode.label", "Multiplayer model"),
                    ModelModeBinding,
                    [
                        new(NagatoModelMode.手部模型, Text("config.modelMode.hand", "Hand model")),
                        new(NagatoModelMode.腿部模型, Text("config.modelMode.legs", "Leg model"))
                    ],
                    presentation: ModSettingsChoicePresentation.Dropdown)
                .AddChoice("card_frame_mode", Text("config.cardFrame.label", "Custom card frame"),
                    CardFrameBinding,
                    [
                        new(NagatoCardFrameMode.卡框一, Text("config.cardFrame.first", "Frame 1 (Torii)")),
                        new(NagatoCardFrameMode.卡框二, Text("config.cardFrame.second", "Frame 2 (Sakura Moon)")),
                        new(NagatoCardFrameMode.卡框三, Text("config.cardFrame.third", "Frame 3 (Sakura Crest)"))
                    ],
                    presentation: ModSettingsChoicePresentation.Dropdown)
                .AddToggle("fourth_act", Text("config.fourthAct.label", "Enter the fourth act"),
                    FourthActBinding,
                    Text("config.fourthAct.description", "Applies to new runs. Multiplayer uses the host's setting. Saved runs retain their original route."))
                .AddToggle("nagato_events", Text("config.events.label", "Enable Nagato events"),
                    NagatoEventsBinding,
                    Text("config.events.description", "Allow the Mirror Sea rift to appear in new runs. Multiplayer uses the host's setting."))
                .AddToggle("nagato_only", Text("config.nagatoOnly.label", "Restrict Nagato events and Act IV to Nagato"),
                    NagatoOnlyBinding,
                    Text("config.nagatoOnly.description", "When enabled, only runs started as Nagato can access these features. In multiplayer, the host’s setting and character apply to everyone."))
                .AddToggle("backyard_rest_site", Text("config.backyardRestSite.label", "Rest in the backyard"),
                    BackyardRestSiteBinding,
                    Text("config.backyardRestSite.description", "Show your furnished backyard at standard rest sites on this device."))
                .AddToggle("custom_battle_rewards", Text("config.battleRewards.label", "Enable Nagato battle results screen"),
                    CustomBattleRewardsBinding,
                    Text("config.battleRewards.description", "Local visual setting. Disable to use the original rewards screen next time."))
                .AddButton("reset_defaults", Text("config.reset.label", "Nagato settings"),
                    Text("config.reset.button", "Reset to defaults"), ResetDefaults)));
    }

    private static void ResetDefaults(IModSettingsUiActionHost host)
    {
        var defaults = new NagatoConfig();
        Reset(ModelModeBinding, defaults.多人模式使用哪种模型);
        Reset(CardFrameBinding, defaults.选用哪种卡框);
        Reset(FourthActBinding, defaults.进入第四幕);
        Reset(BackyardRestSiteBinding, defaults.BackyardRestSite);
        Reset(CustomBattleRewardsBinding, defaults.CustomBattleRewards);
        Reset(NagatoEventsBinding, defaults.NagatoEvents);
        Reset(NagatoOnlyBinding, defaults.NagatoOnly);
        Reset(LoadingTutorialBinding, defaults.ShowLoadingTutorial);
        host.RequestRefreshAfterDataModelBatchChange();

        void Reset<T>(ModSettingsValueBinding<NagatoConfig, T> binding, T value)
        {
            binding.Write(value);
            host.MarkDirty(binding);
        }
    }

    private static ModSettingsText Text(string key, string fallback) =>
        ModSettingsText.I18N(Localization, key, fallback);
}
