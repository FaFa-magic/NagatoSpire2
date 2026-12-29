using MegaCrit.Sts2.Core.Entities.Cards;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

internal enum KamuiOrder
{
    None,
    Attack,
    Skill,
    Eclipse
}

internal sealed class KamuiCrossfire
{
    internal const int SalvoSize = 7;
    internal const int SalvoLimit = 4;
    internal const int BreakThreshold = SalvoLimit * 2;
    private int _banked;
    private int _attacks;
    private int _skills;
    private int _powers;

    internal KamuiOrder Order { get; private set; }
    internal int Crew { get; private set; } = 1;
    internal int Cycle { get; private set; }
    internal int Limit => Order == KamuiOrder.Eclipse ? BreakThreshold - _banked : SalvoLimit;
    internal int Attacks => _attacks;
    internal int Skills => _skills;
    internal int Effort => _powers + (Order switch
    {
        KamuiOrder.Attack => _attacks,
        KamuiOrder.Skill => _skills,
        _ => Math.Min(_attacks, _skills)
    });
    internal int Blocked => Math.Min(Limit, Effort / Crew);
    internal int Total => _banked + Blocked;
    internal bool Broken => Total == BreakThreshold;
    internal int Hits => SalvoSize - Math.Min(SalvoLimit, Blocked);
    internal int SalvoDamage(bool deadly, KamuiOrder order) =>
        (order == KamuiOrder.Attack ? 8 : 9) + (deadly ? 1 : 0) + Cycle;

    internal int EclipseDamage(bool deadly) => Broken ? 0 : (10 - Total) * (deadly ? 11 : 10) + Cycle * 10;

    internal void Begin(KamuiOrder order, int players)
    {
        if (Order == order)
            return;

        if (order == KamuiOrder.Attack)
        {
            if (Order == KamuiOrder.Eclipse)
                Cycle++;
            _banked = 0;
        }
        else
            _banked = Total;
        Order = order;
        Crew = Math.Max(1, players);
        _attacks = _skills = _powers = 0;
    }

    internal bool Record(CardType type)
    {
        if (Blocked == Limit)
            return false;

        switch (type)
        {
            case CardType.Attack when Order != KamuiOrder.Skill:
                _attacks++;
                break;
            case CardType.Skill when Order != KamuiOrder.Attack:
                _skills++;
                break;
            case CardType.Power:
                _powers++;
                break;
            default:
                return false;
        }
        return true;
    }
}
