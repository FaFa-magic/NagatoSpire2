using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(MirrorSea))]
public sealed class TideLanterns : MirrorSeaEvent
{
    private const int AllLit = 0b1111;
    private const int SafeGold = 50;
    private static readonly int[] OpeningBoards = [3, 5, 6, 7, 9, 10, 11, 12, 13, 14];
    private static readonly string[] Directions = ["NORTH", "EAST", "SOUTH", "WEST"];
    private static readonly Vector4 Frame = new(140, 188, 1515, 824);
    private static readonly Vector4[] Panes =
    [
        new(1039, 279, 63, 92), new(1196, 414, 51, 72),
        new(1029, 691, 40, 56), new(450, 303, 61, 86)
    ];
    private ShaderMaterial? _lanterns;

    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://NagatoSpire2/images/events/tide_lanterns.png");

    public override void OnRoomEnter()
    {
        base.OnRoomEnter();
        _lanterns = SetMirrorPortrait();
        _lanterns?.SetShaderParameter("frame", Frame);
        _lanterns?.SetShaderParameter("panes", Panes);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var collect = new EventOption(this, Collect, InitialOptionKey("COLLECT"));
        collect.Description.Add("Gold", SafeGold);
        return [new EventOption(this, () => Play(Rng.NextItem(OpeningBoards), 3), InitialOptionKey("LIGHT")), collect];
    }

    private async Task Collect()
    {
        await PlayerCmd.GainGold(SafeGold, Owner!);
        SetEventFinished(PageDescription("COLLECTED"));
    }

    private async Task Play(int lights, int moves)
    {
        ShowLights(lights);
        if (lights == AllLit)
        {
            var relic = RelicFactory.PullNextRelicFromFront(Owner!, Rng).ToMutable();
            await RelicCmd.Obtain(relic, Owner!);
            var result = PageDescription("LIT");
            result.Add("Relic", relic.Title.GetFormattedText());
            SetEventFinished(result);
            return;
        }
        if (moves == 0)
        {
            SetEventFinished(PageDescription("LOST"));
            return;
        }

        var description = PageDescription("PLAY");
        description.Add("Moves", moves);
        var options = Directions.Select((direction, i) =>
        {
            int opposite = 1 << ((i + 2) % 4);
            int next = lights ^ (AllLit ^ opposite);
            var option = new EventOption(this, () => Play(next, moves - 1), ModOptionKey("PLAY", direction));
            option.Description.Add("State", PageDescription((lights & (1 << i)) == 0 ? "DARK" : "BRIGHT"));
            return option;
        }).ToArray();
        if (moves == 3)
            MarkLanterns(options);
        SetEventState(description, options);
    }

    private void MarkLanterns(EventOption[] options)
    {
        if (Node?.GetNodeOrNull<TextureRect>("%Portrait") is not { } portrait)
            return;

        var font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        for (int i = 0; i < Panes.Length; i++)
        {
            var pane = Panes[i];
            var center = new Vector2(Frame.X + pane.X * Frame.Z / 1774, Frame.Y + pane.Y * Frame.W / 887);
            var label = new Label
            {
                Text = options[i].Title.GetFormattedText()[..1],
                Position = center - Vector2.One * 22,
                Size = Vector2.One * 44,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", 23);
            label.AddThemeColorOverride("font_color", new Color("fff2cb"));
            portrait.AddChild(label);
        }
    }

    private void ShowLights(int lights)
    {
        _lanterns?.SetShaderParameter("lamps",
            new Vector4(lights & 1, lights >> 1 & 1, lights >> 2 & 1, lights >> 3 & 1));
    }
}
