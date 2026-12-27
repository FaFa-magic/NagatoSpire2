using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal static class FleetRegisterGlint
{
	internal const string ShaderPath = "res://NagatoSpire2/shaders/cards/fleet_register_glint.gdshader";
	private static readonly NodePath GlintPath = new("FleetRegisterGlint");
	private static ShaderMaterial? _material;

	internal static void Refresh(NCard node)
	{
		var glint = _material == null ? null : node.CardVfxContainer.GetNodeOrNull<ColorRect>(GlintPath);
		if (!ShouldShow(node))
		{
			glint?.Hide();
			return;
		}

		if (glint == null)
		{
			_material ??= new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
			glint = new ColorRect
			{
				Name = nameof(FleetRegisterGlint),
				Position = new Vector2(-123f, -151f),
				Size = new Vector2(246f, 170f),
				MouseFilter = Control.MouseFilterEnum.Ignore,
				Material = _material
			};
			node.CardVfxContainer.AddChild(glint);
			glint.SetInstanceShaderParameter("phase", glint.GetInstanceId() % 997 / 997f);
		}
		glint.Show();
	}

	private static bool ShouldShow(NCard node) =>
		node.Visibility == ModelVisibility.Visible && node.Model is { IsMutable: true } card &&
		LocalContext.IsMine(card) && card.Owner?.Creature is { IsDead: false } owner &&
		owner.GetPower<FleetRegisterPower>() is { Amount: > 0 } power && !CombatManager.Instance.IsOverOrEnding &&
		card.Pile is { IsCombatPile: true, Type: not PileType.Play } &&
		(card.Affliction is Sealed || !card.Keywords.Contains(CardKeyword.Unplayable)) &&
		power.FirstPlay(card.Id) == null;
}
