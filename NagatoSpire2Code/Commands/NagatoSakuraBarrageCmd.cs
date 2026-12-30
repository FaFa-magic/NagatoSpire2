using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Networking;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

public static class NagatoSakuraBarrageCmd
{
	public static async Task Fire(PlayerChoiceContext choiceContext, Player player, decimal largeDamage, decimal smallDamage)
	{
		if (player.Creature.CombatState is not { } combat || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var targets = combat.HittableEnemies.Where(enemy => enemy.CombatId.HasValue).OrderBy(enemy => enemy.CombatId).ToArray();
		if (targets.Length == 0)
			return;
		var plan = await SynchronizePlan(player, targets);
		if (player.Creature.CombatState != combat || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var shots = plan.Projectiles;
		var contacts = plan.Contacts;
		var spent = new bool[shots.Length];
		var vfx = CreateVisual(shots, player);
		float time = 0f;
		try
		{
			foreach (var contact in contacts)
			{
				if (player.Creature.CombatState != combat || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
					break;
				if (spent[contact.Projectile])
					continue;
				var target = combat.HittableEnemies.FirstOrDefault(enemy => enemy.CombatId == contact.CreatureId);
				if (target == null)
					continue;
				await Advance(contact.Time);
				if (!target.IsHittable || target.CombatState != combat || player.Creature.CombatState != combat ||
					CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
					continue;
				spent[contact.Projectile] = true;
				if (GodotObject.IsInstanceValid(vfx))
					vfx!.Impact(contact.Projectile);
				using (NagatoBarrageTiming.Enter())
					await CreatureCmd.Damage(choiceContext, target, shots[contact.Projectile].Large ? largeDamage : smallDamage,
						ValueProp.Unpowered | ValueProp.SkipHurtAnim, player.Creature);
			}
			if (!CombatManager.Instance.IsOverOrEnding && !player.Creature.IsDead && player.Creature.CombatState == combat)
				await Advance(shots.Max(shot => shot.EndTime) + 0.4f);
		}
		finally
		{
			if (GodotObject.IsInstanceValid(vfx))
				vfx!.QueueFree();
		}

		async Task Advance(float next)
		{
			float duration = GodotObject.IsInstanceValid(vfx) ? vfx!.AdvanceTo(next) : next - time;
			if (duration > 0f)
				await Cmd.CustomScaledWait(duration, duration);
			if (GodotObject.IsInstanceValid(vfx))
				vfx!.SnapTo(next);
			time = next;
		}
	}

	private static async Task<SakuraBarragePattern.Plan> SynchronizePlan(Player player, Creature[] targets)
	{
		var ids = targets.Select(target => target.CombatId!.Value).ToArray();
		var minions = targets.Where(target => target.HasPower<MinionPower>()).Select(target => target.CombatId!.Value).ToHashSet();
		List<int> BuildPlan() => SakuraBarragePattern.EncodePlan(CaptureBounds(targets, player.Creature), minions);
		if (TestMode.IsOn && RunManager.Instance.PlayerChoiceSynchronizer == null)
			return SakuraBarragePattern.DecodePlan(BuildPlan(), ids, minions);
		var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
		uint choiceId = synchronizer.ReserveChoiceId(player);
		var data = await NagatoHostChoiceSync.Resolve(player, choiceId, () => Task.FromResult(BuildPlan()));
		return SakuraBarragePattern.DecodePlan(data, ids, minions);
	}

	private static SakuraBarragePattern.Bounds[] CaptureBounds(Creature[] targets, Creature shooter)
	{
		var boxes = new List<SakuraBarragePattern.Bounds>(targets.Length);
		for (int i = 0; i < targets.Length; i++)
		{
			var target = targets[i];
			if (!NonInteractiveMode.IsActive && NCombatRoom.Instance?.GetCreatureNode(target) is { } node &&
				node.Hitbox.Size.X > 0f && node.Hitbox.Size.Y > 0f && node.GetViewportRect().Size.X > 0f && node.GetViewportRect().Size.Y > 0f)
			{
				var viewport = node.GetViewportRect();
				var hitbox = node.Hitbox;
				var transform = NMirrorSeaChase.BarrageHitboxTransform(node, shooter);
				Vector2[] corners = [transform * Vector2.Zero, transform * new Vector2(hitbox.Size.X, 0f),
					transform * hitbox.Size, transform * new Vector2(0f, hitbox.Size.Y)];
				boxes.Add(new(target.CombatId!.Value,
					(corners.Min(point => point.X) - viewport.Position.X) / viewport.Size.X * SakuraBarragePattern.Width,
					(corners.Min(point => point.Y) - viewport.Position.Y) / viewport.Size.Y * SakuraBarragePattern.Height,
					(corners.Max(point => point.X) - viewport.Position.X) / viewport.Size.X * SakuraBarragePattern.Width,
					(corners.Max(point => point.Y) - viewport.Position.Y) / viewport.Size.Y * SakuraBarragePattern.Height));
			}
			else
				boxes.Add(new(target.CombatId!.Value, 1100f + i * 180f, 470f, 1260f + i * 180f, 730f));
		}
		return boxes.ToArray();
	}

	private static NSakuraBarrageVfx? CreateVisual(SakuraBarragePattern.Projectile[] shots, Player player)
	{
		if (NonInteractiveMode.IsActive || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant ||
			NCombatRoom.Instance is not { } room)
			return null;
		var vfx = new NSakuraBarrageVfx();
		vfx.Initialize(shots,
			() => GodotObject.IsInstanceValid(room) && NCombatRoom.Instance == room && !player.Creature.IsDead &&
				!CombatManager.Instance.IsOverOrEnding);
		room.CombatVfxContainer.AddChild(vfx);
		return vfx;
	}
}
