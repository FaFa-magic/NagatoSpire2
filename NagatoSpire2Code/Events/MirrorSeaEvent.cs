using Godot;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

public abstract class MirrorSeaEvent : ModEventTemplate
{
    public override bool IsAllowed(IRunState runState) =>
        runState.Act is MirrorSea && !(runState is RunState state &&
            InkStainedSteelSakuraRun.Data.TryGet(state, out var settings) && !settings.NagatoEvents);

    protected ShaderMaterial? SetMirrorPortrait()
    {
        if (Node?.GetNodeOrNull<TextureRect>("%Portrait") is not { } portrait)
            return null;

        var material = new ShaderMaterial
        {
            Shader = ResourceLoader.Load<Shader>("res://NagatoSpire2/shaders/events/mirror_sea_event.gdshader")
        };
        portrait.StretchMode = TextureRect.StretchModeEnum.Scale;
        portrait.Material = material;
        return material;
    }
}
