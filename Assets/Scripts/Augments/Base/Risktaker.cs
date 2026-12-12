using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Risktaker", fileName = "Risktaker")]
public class Risktaker : Augment
{
    public int penalty = 3;

    // Per-fight memory, stored on the owner (never in this asset's fields):
    // 0 = Idle: the next attack/defense roll is the FIRST of a round
    // 1 = Pressed: button was pressed, the next roll gets advantage
    // 2 = PendingPenalty: first roll had advantage, so the second roll gets -3
    // 3 = PendingAdvantage: first roll had -3, so the second roll gets advantage
    const int Idle = 0, Pressed = 1, PendingPenalty = 2, PendingAdvantage = 3;

    // The button asks this to decide whether it may slide up.
    public bool IsFirstRollOfRound(Combatant owner)
    {
        return owner.GetCounter(this) == Idle;
    }

    // Called by the Risktaker button when the player presses it.
    public void Activate(Combatant owner)
    {
        if (owner.GetCounter(this) == Idle) owner.SetCounter(this, Pressed);
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner) return;                                   // only our own rolls
        if (ctx.Type != RollType.Attack && ctx.Type != RollType.Defense) return;  // not damage/initiative

        switch (owner.GetCounter(this))
        {
            case Idle:                       // first roll, button not pressed
                ctx.Bonus -= penalty;
                if (ctx.Type == RollType.Attack) CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("RISKTAKER", -penalty));
                owner.SetCounter(this, PendingAdvantage);
                break;
            case Pressed:                    // first roll, button pressed
                GiveAdvantage(ctx);
                owner.SetCounter(this, PendingPenalty);
                break;
            case PendingPenalty:             // second roll after choosing advantage
                ctx.Bonus -= penalty;
                if (ctx.Type == RollType.Attack) CombatNotes.AttackSources.Add(new KeyValuePair<string, int>("RISKTAKER", -penalty));
                owner.SetCounter(this, Idle);
                break;
            case PendingAdvantage:           // second roll after taking the penalty
                GiveAdvantage(ctx);
                owner.SetCounter(this, Idle);
                break;
        }
    }

    static void GiveAdvantage(RollContext ctx)
    {
        ctx.Advantage = Mathf.Clamp(ctx.Advantage + 1, -1, 1);
    }

    public override void OnFightStart(Combatant owner) { owner.SetCounter(this, Idle); }
    public override void OnFightEnd(Combatant owner, bool won) { owner.SetCounter(this, Idle); }
}