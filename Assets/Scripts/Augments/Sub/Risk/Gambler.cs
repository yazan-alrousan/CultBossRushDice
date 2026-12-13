using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Gambler", fileName = "Gambler")]
public class Gambler : RiskAugment
{
    public int critReductionPerEven = 1;   // crit requirement lowered per even attack roll
    public int damagePenaltyPerOdd = 5;    // next crit's damage lowered per odd attack roll
    public int minCritDamage = 10;         // the penalty can't push the crit's damage below this
    public override int GetCritShift(Combatant owner) { return -Evens(owner) * critReductionPerEven; }

    public override string GetCritNote(Combatant owner)
    {
        int odds = Odds(owner);
        return odds > 0 ? "CRIT DMG -" + odds * damagePenaltyPerOdd + " (MIN " + minCritDamage + ")" : null;
    }
    // Counter layout (state lives on the owner, never in this shared asset):
    //   counter / 10000       = even stacks
    //   (counter / 10) % 1000 = odd stacks
    //   counter % 10          = 1 while a crit's damage roll is still pending
    int Evens(Combatant o) { return o.GetCounter(this) / 10000; }
    int Odds(Combatant o) { return (o.GetCounter(this) / 10) % 1000; }
    bool CritPending(Combatant o) { return o.GetCounter(this) % 10 == 1; }
    void Set(Combatant o, int evens, int odds, bool pending)
    {
        o.SetCounter(this, evens * 10000 + Mathf.Min(odds, 999) * 10 + (pending ? 1 : 0));
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Attack) return;

        int reduction = Evens(owner) * critReductionPerEven;
        ctx.CritThreshold = Mathf.Max(2, ctx.CritThreshold - reduction);   // never overlaps a nat 1
    }

    public override void AfterRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;

        if (ctx.Type == RollType.Attack)
        {
            int evens = Evens(owner), odds = Odds(owner);

            bool forcedCrit = owner.ImmolateActive;   // Immolate guarantees a crit on this attack

            if (ctx.IsCrit || forcedCrit)
            {
                // Crit: the lowered requirement resets now, the odd penalty waits for the damage roll
                Set(owner, 0, odds, true);
            }
            else
            {
                if (ctx.Natural % 2 == 0) evens++;   // parity of the raw die
                else odds++;
                Set(owner, evens, odds, false);
            }
        }
        else if (ctx.Type == RollType.Damage && CritPending(owner))
        {
            int odds = Odds(owner);
            if (odds > 0) ReduceDamage(ctx, odds * damagePenaltyPerOdd);
            Set(owner, 0, 0, false);   // everything resets once the crit has dealt its damage
        }
    }

    // Lowers the final damage by 'amount' (after the crit multiplier), but never below minCritDamage
    // (and never raises it if it was already below the minimum).
    void ReduceDamage(RollContext ctx, int amount)
    {
        int before = ctx.Total;
        int target = Mathf.Min(before, Mathf.Max(minCritDamage, before - amount));
        if (target >= before) return;

        ctx.FlatAfterMultiplier += target - before;   // 46 -> 41 is exactly -5
        ctx.FlatAfterLabel = "GAMBLER";
    }
}