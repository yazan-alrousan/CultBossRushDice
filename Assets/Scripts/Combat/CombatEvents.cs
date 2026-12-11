using System;

/// <summary>
/// Global combat announcements. Dice animations, sounds, VFX and UI listen here,
/// so nobody needs to edit combat code to react to it. Unsubscribe in OnDisable.
/// </summary>
public static class CombatEvents
{
    public static event Action<Combatant, Combatant> FightStarted;   // (player, enemy)
    public static event Action<RollContext> RollMade;                // every roll, after augments
    public static event Action<AttackOutcome> AttackResolved;        // hit or blocked, damage known
    public static event Action<Combatant, bool> FightEnded;          // (player, playerWon)

    public static void RaiseFightStarted(Combatant p, Combatant e) { if (FightStarted != null) FightStarted(p, e); }
    public static void RaiseRollMade(RollContext ctx) { if (RollMade != null) RollMade(ctx); }
    public static void RaiseAttackResolved(AttackOutcome o) { if (AttackResolved != null) AttackResolved(o); }
    public static void RaiseFightEnded(Combatant p, bool won) { if (FightEnded != null) FightEnded(p, won); }
}
