using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Cripple", fileName = "Cripple")]
public class Cripple : OffenseAugment
{
    public int debuffPerStack = 2;

    // One counter holds both numbers (augment fields are shared, so state lives on the owner):
    //   counter % 100 = banked stacks from odd hits (waiting for an even hit)
    //   counter / 100 = stacks currently debuffing the enemy's next attack
    int Banked(Combatant o) { return o.GetCounter(this) % 100; }
    int Active(Combatant o) { return o.GetCounter(this) / 100; }
    void Set(Combatant o, int banked, int active) { o.SetCounter(this, active * 100 + banked); }

   public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Attacker != owner) return;        // only our own attacks
        if (!outcome.Hit) return;                     // successful hits only

        int banked = Banked(owner);
        int active = Active(owner);

        if (outcome.AttackRoll.Natural % 2 == 0)        // even: apply banked stacks + this one
        {
            active += banked + 1;
            banked = 0;
        }
        else                                          // odd: bank a stack for later
        {
            banked += 1;
        }
        Set(owner, banked, active);
    }

    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller == owner) return;              // only the enemy's rolls
        if (ctx.Type != RollType.Attack) return;      // only their offense rolls

        int active = Active(owner);
        if (active <= 0) return;

        ctx.Bonus -= active * debuffPerStack;
        CombatNotes.CrippleTriggered = true;   // new
        Set(owner, Banked(owner), 0);                 // debuff is used up
    }

    public override void OnFightStart(Combatant owner) { owner.SetCounter(this, 0); }
    public override void OnFightEnd(Combatant owner, bool won) { owner.SetCounter(this, 0); }
}