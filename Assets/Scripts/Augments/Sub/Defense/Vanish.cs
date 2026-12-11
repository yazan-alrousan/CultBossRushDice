using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Vanish", fileName = "Vanish")]
public class Vanish : DefenseAugment
{
    public int minDifference = 5;   // defense total must beat the attack total by this much
    public int damageBonus = 5;

    // Counter bit flags:
    const int DodgeReady = 1;    // the enemy's next attack automatically misses
    const int DamageBuff = 2;    // +5 on the next damage roll
    const int ForcedNow = 4;     // the attack being resolved was a Vanish dodge (can't retrigger)

    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Defender != owner) return;       // only when WE were attacked

        int flags = owner.GetCounter(this);

        // A Vanish-forced dodge never triggers Vanish again
        if ((flags & ForcedNow) != 0) { owner.SetCounter(this, flags & ~ForcedNow); return; }

        if (outcome.Hit || outcome.CritFail) return;           // needs a real dodge, not a nat 1 whiff
        if (outcome.DefenseRoll == null || outcome.AttackRoll == null) return;

        int difference = outcome.DefenseRoll.Total - outcome.AttackRoll.Total;
        if (difference < minDifference) return;

        // Bits can't stack: setting a bit that's already set changes nothing
        owner.SetCounter(this, flags | DodgeReady | DamageBuff);
        CombatNotes.Pending = "VANISH";
    }

    public override bool ConsumeGuaranteedDodge(Combatant owner)
    {
        int flags = owner.GetCounter(this);
        if ((flags & DodgeReady) == 0) return false;
        owner.SetCounter(this, (flags & ~DodgeReady) | ForcedNow);
        return true;
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Damage) return;
        int flags = owner.GetCounter(this);
        if ((flags & DamageBuff) == 0) return;

        ctx.Bonus += damageBonus;
        owner.SetCounter(this, flags & ~DamageBuff);
    }
}