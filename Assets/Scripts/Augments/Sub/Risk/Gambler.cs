using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Gambler", fileName = "Gambler")]
public class Gambler : RiskAugment
{
    public int maxOddStacks = 3;

    // One counter holds both numbers (state lives on the owner, not in this shared asset):
    //   counter / 10 = even stacks (each lowers the crit threshold by 1, no limit)
    //   counter % 10 = odd stacks  (each raises it by 1, capped at maxOddStacks)
    int Evens(Combatant o) { return o.GetCounter(this) / 10; }
    int Odds(Combatant o) { return o.GetCounter(this) % 10; }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Attack) return;

        int change = Odds(owner) - Evens(owner);                        // positive = harder to crit
        ctx.CritThreshold = Mathf.Max(2, ctx.CritThreshold + change);   // never overlaps a nat 1
    }

    public override void AfterRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Attack) return;

        int evens = Evens(owner), odds = Odds(owner);

        if (ctx.Natural % 2 == 0) evens++;                  // parity of the raw die only
        else odds = Mathf.Min(odds + 1, maxOddStacks);

        owner.SetCounter(this, evens * 10 + odds);
    }
}