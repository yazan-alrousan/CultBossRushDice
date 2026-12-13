using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Risktaker", fileName = "Risktaker")]
public class Risktaker : Augment
{
    public int penalty = 3;

    // Per-fight memory, stored on the owner (never in this asset's fields):
    // 0 = Idle: the next attack/defense roll is the FIRST of a round
    // 1 = PickAdv: ADVANTAGE button pressed, the next roll gets advantage
    // 2 = PickPen: -3 button pressed, the next roll gets -3
    // 3 = PendingPenalty: first roll had advantage, so the second roll gets -3
    // 4 = PendingAdvantage: first roll had -3, so the second roll gets advantage
    const int Idle = 0, PickAdv = 1, PickPen = 2, PendingPenalty = 3, PendingAdvantage = 4;

    // The prompt asks this to decide whether it may slide up.
    public bool IsFirstRollOfRound(Combatant owner) { return owner.GetCounter(this) == Idle; }

    // Called by the two buttons.
    public void Activate(Combatant owner, bool advantage)
    {
        if (owner.GetCounter(this) == Idle) owner.SetCounter(this, advantage ? PickAdv : PickPen);
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;
        if (ctx.Type != RollType.Attack && ctx.Type != RollType.Defense) return;

        switch (owner.GetCounter(this))
        {
            case PickAdv:                    // first roll, advantage chosen
                GiveAdvantage(ctx);
                owner.SetCounter(this, PendingPenalty);
                break;
            case Idle:                       // safety fallback: no choice was made
            case PickPen:                    // first roll, -3 chosen
                ApplyPenalty(ctx);
                owner.SetCounter(this, PendingAdvantage);
                break;
            case PendingPenalty:             // second roll after choosing advantage
                ApplyPenalty(ctx);
                owner.SetCounter(this, Idle);
                break;
            case PendingAdvantage:           // second roll after taking the penalty
                GiveAdvantage(ctx);
                owner.SetCounter(this, Idle);
                break;
        }
    }

    void ApplyPenalty(RollContext ctx)
    {
        ctx.Bonus -= penalty;
        if (ctx.Type == RollType.Attack)
            CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("RISKTAKER", -penalty));
    }

    static void GiveAdvantage(RollContext ctx)
    {
        ctx.Advantage = Mathf.Clamp(ctx.Advantage + 1, -1, 1);
    }

    public override void OnFightStart(Combatant owner) { owner.SetCounter(this, Idle); }
    public override void OnFightEnd(Combatant owner, bool won) { owner.SetCounter(this, Idle); }
}