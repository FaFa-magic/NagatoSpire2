using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code;

internal sealed partial class ModernApi : GameApi
{
    internal override bool IsModern => true;
    internal override Type MultiplayerScalingType => typeof(MultiplayerScalingModel);
    internal override bool IsBlitz(GameMode mode) => mode == GameMode.Blitz;
    internal override AscensionManager Ascension(SerializableRun save) =>
        new(save.GameMode, AscensionManager.ClampToMode(save.GameMode, save.Ascension));
    internal override IReadOnlyList<MapCoord> Visited(IRunState run) => run.VisitedMapCoords;
    internal override void GenerateRooms(ActModel act, RunState run) => act.GenerateRooms(run);
    internal override Task ConvertHealing(Creature target, decimal amount) =>
        CreatureCmd.Damage(new BlockingPlayerChoiceContext(), [target], amount,
            ValueProp.Unpowered, null, null, null, ModifyDamageHookType.None);

    internal override void AlignRewardTip(NHoverTipSet tips, NRewardButton button)
    {
        var rect = button.GetGlobalRect();
        float pad = 48f * Mathf.Max(0.5f, button.GetGlobalTransform().Scale.X);
        tips.SetAlignment(new Rect2(rect.Position, new Vector2(rect.Size.X + pad, rect.Size.Y)), HoverTipAlignment.Right);
    }
}
