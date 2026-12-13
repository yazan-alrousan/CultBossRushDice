using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Critter", fileName = "Critter")]
public class Critter : RiskAugment
{
    public int critReduction = 2;   // crit on 18, 19, 20
    public int penalty = 2;
    public override int GetCritShift(Combatant owner) { return -critReduction; }

    const int Penalized = 1;

    static bool IsAtkOrDef(RollContext ctx)
    {
        return ctx.Type == RollType.Attack || ctx.Type == RollType.Defense;
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;

        if (ctx.Type == RollType.Attack)
            ctx.CritThreshold = Mathf.Max(2, ctx.CritThreshold - critReduction);

        if (IsAtkOrDef(ctx) && owner.GetCounter(this) == Penalized)
        {
            ctx.Bonus -= penalty;
            if (ctx.Type == RollType.Attack) CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("CRITTER", -penalty));
            owner.SetCounter(this, 0);
        }
    }

    public override void AfterRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || !IsAtkOrDef(ctx)) return;

        if (ctx.Natural == 1 || ctx.Total == 1)
            owner.SetCounter(this, Penalized);
    }
}