using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Currency;
using STS2RitsuLib;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoDiamondCounter : NNagatoDiamondDisplay
{
	private NTopBar _topBar = null!;

	public static void Register() => RitsuLibFramework.GetNodeAttachmentRegistry(MainFile.ModId)
		.RegisterReadyChild<NTopBar, NNagatoDiamondCounter>("diamond-counter", _ => new(),
			(topBar, counter) => counter._topBar = topBar, new NodeAttachmentOptions
			{
				Name = "NagatoDiamondCounter",
				AttachParentSelector = parent => parent.GetNode<Control>("%TopBarGold").GetParent(),
				InsertAfterName = "TopBarGold",
				DuplicatePolicy = NodeAttachmentDuplicatePolicy.SkipIfExistingByName
			});

	public override void _Ready() => InitializeDisplay(_topBar.Gold, "GoldIcon", "GoldLabel");

	public override void _Process(double delta)
	{
		NagatoDiamonds.Update(delta);
		var run = RunManager.Instance.DebugOnlyGetState();
		var player = run == null ? null : LocalContext.GetMe(run);
#if STS2_111
		Visible = run?.GameMode == GameMode.Standard && player?.Character is NagatoCharacter;
#else
		Visible = run is { GameMode: GameMode.Standard, IsCustomGame: false } && player?.Character is NagatoCharacter;
#endif
		if (!Visible || player == null)
			return;
		SetBalance(NagatoDiamonds.GetBalance(player));
	}
}
