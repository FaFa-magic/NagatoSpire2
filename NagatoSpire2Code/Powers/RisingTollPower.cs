using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class RisingTollPower : NagatoPowerModel
{
    private int _surcharge;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => _surcharge;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    private void SetSurcharge(int amount)
    {
        if (_surcharge == amount)
            return;
        _surcharge = amount;
        InvokeDisplayAmountChanged();
        if (Owner.Player?.PlayerCombatState is { } state)
            foreach (var card in state.Hand.Cards)
                card.InvokeEnergyCostChanged();
    }

    public override Task AfterShuffle(PlayerChoiceContext choiceContext, Player shuffler)
    {
        if (shuffler == Owner.Player)
        {
            Flash();
            SetSurcharge(_surcharge + DynamicVars.Energy.IntValue);
        }
        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (_surcharge == 0 || card.Owner != Owner.Player || card.EnergyCost.CostsX || card.EnergyCost.Canonical < 0)
            return false;
        modifiedCost += _surcharge;
        return true;
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        SetSurcharge(0);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        SetSurcharge(0);
        return Task.CompletedTask;
    }
}
