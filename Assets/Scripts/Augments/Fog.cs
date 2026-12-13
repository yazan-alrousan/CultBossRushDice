using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Enemy/Fog", fileName = "Fog")]
public class Fog : Augment
{
    public int triggerAttacks = 3;   // enemy attacks before the fog starts
    public int fogLoops = 3;         // player loops (attack + defend) the fog lasts

    // Counter: 0-2 = enemy attacks counted, 10+n = fog active with n loops left, 100 = used up
    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Attacker != owner) return;   // only the enemy's own attacks
        int c = owner.GetCounter(this);
        if (c >= 100) return;

        if (c >= 10)                              // fog running: one loop just finished
        {
            int left = c - 10 - 1;
            if (left <= 0) { FogStatus.Active = false; owner.SetCounter(this, 100); }
            else owner.SetCounter(this, 10 + left);
        }
        else
        {
            c++;
            if (c >= triggerAttacks) { FogStatus.Active = true; owner.SetCounter(this, 10 + fogLoops); }
            else owner.SetCounter(this, c);
        }
    }

    public override void OnFightStart(Combatant owner) { FogStatus.Reset(); }
    public override void OnFightEnd(Combatant owner, bool won) { FogStatus.Reset(); }
}