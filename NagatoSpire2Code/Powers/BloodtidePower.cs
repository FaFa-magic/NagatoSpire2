using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Afflictions;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class BloodtidePower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => HoverTipFactory.FromAffliction<Bloodtide>(Amount);

    private static IEnumerable<CardModel> Cards(Creature owner) =>
        owner.CombatState?.RunState.Players.SelectMany(player => player.PlayerCombatState?.AllCards ?? []) ?? [];

    public override async Task BeforeCombatStart()
    {
        foreach (var card in Cards(Owner).ToArray())
            await AfterCardEnteredCombat(card);
    }

    public override Task AfterCardEnteredCombat(CardModel card) =>
        card.Affliction == null ? CardCmd.Afflict<Bloodtide>(card, Amount) : Task.CompletedTask;

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card.Affliction is Bloodtide tide && tide.Amount != Amount)
            tide.Amount = Amount;
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power != this)
            return Task.CompletedTask;
        foreach (var card in Cards(Owner))
            if (card.Affliction is Bloodtide tide)
                tide.Amount = Amount;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Affliction is not Bloodtide || Owner.IsDead || Owner.CombatState is not { } combat ||
            CombatManager.Instance.IsOverOrEnding)
            return;

        Flash();
        foreach (var enemy in combat.Enemies.ToArray())
            if (enemy.IsAlive && enemy.CurrentHp < enemy.MaxHp)
                await CreatureCmd.Heal(enemy, Amount);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        foreach (var card in Cards(oldOwner))
            if (card.Affliction is Bloodtide)
                CardCmd.ClearAffliction(card);
        return Task.CompletedTask;
    }
}
