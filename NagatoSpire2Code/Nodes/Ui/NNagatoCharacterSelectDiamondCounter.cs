using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using NagatoSpire2.NagatoSpire2Code.Currency;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoCharacterSelectDiamondCounter : NNagatoDiamondDisplay
{
	private const string CounterName = "NagatoDiamondCounter";
	private const string RowPath = "InfoPanel/VBoxContainer/HpGoldSpacer/HpGold";
	private int _profileId = -1;
	private double _refreshAfter;

	public static void Update(NCharacterSelectScreen screen, bool visible)
	{
		var row = screen.GetNode<HBoxContainer>(RowPath);
		var counter = row.GetNodeOrNull<NNagatoCharacterSelectDiamondCounter>(CounterName);
		if (counter == null)
		{
			if (!visible)
				return;
			counter = new NNagatoCharacterSelectDiamondCounter { Name = CounterName };
			row.AddChild(counter);
			row.MoveChild(counter, row.GetNode<Control>("Gold").GetIndex() + 1);
		}
		counter.Visible = visible;
		if (visible)
			counter.Refresh();
	}

	public override void _Ready() => InitializeDisplay(GetParent().GetNode<Control>("Gold"), "Icon", "Label");

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
			return;
		_refreshAfter -= delta;
		if (_profileId != ProfileManager.Instance.CurrentProfileId || _refreshAfter <= 0)
			Refresh();
	}

	private void Refresh()
	{
		_profileId = ProfileManager.Instance.CurrentProfileId;
		_refreshAfter = 1;
		SetBalance(NagatoDiamonds.GetProfileBalance());
	}
}
