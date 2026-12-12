using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Paralyze", fileName = "Paralyze")]
public class Paralyze : RiskAugment
{
    // Counter bit flags (state lives on the owner, never in this shared asset)
    const int EnemySkip = 1;       // the enemy's next attack is skipped
    const int GuaranteedHit = 2;   // your next attack auto-hits
    const int OwnerSkip = 4;       // your next attack turn is skipped
    const int DisadvFresh = 8;     // nat 1 just rolled; becomes armed once this attack resolves
    const int DisadvArmed = 16;    // the enemy's NEXT attack gets disadvantage on your defense roll

    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        int flags = owner.GetCounter(this);

        // A successful crit paralyzes the enemy
        if (outcome.Attacker == owner)
        {
            if (outcome.Hit && outcome.Crit)
            {
                owner.SetCounter(this, flags | EnemySkip | GuaranteedHit);
                CombatNotes.Pending = "PARALYZE";
            }
            return;
        }

        // An enemy attack on us just resolved
        if (outcome.Defender == owner)
        {
            if ((flags & DisadvFresh) != 0)
                owner.SetCounter(this, (flags & ~DisadvFresh) | DisadvArmed);   // arm it for the next attack
            else if ((flags & DisadvArmed) != 0)
                owner.SetCounter(this, flags & ~DisadvArmed);                   // expires even if no defense was rolled
        }
    }

    // A natural 1 on your defense roll paralyzes you
    public override void AfterRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Defense || ctx.Natural != 1) return;
        owner.SetCounter(this, owner.GetCounter(this) | OwnerSkip | DisadvFresh);
        CombatNotes.ParalyzeSelf = true;
    }

    // Disadvantage on the defense roll of the next enemy attack
    public override void BeforeRoll(RollContext ctx, Combatant owner)
    {
        if (ctx.Roller != owner || ctx.Type != RollType.Defense) return;
        int flags = owner.GetCounter(this);
        if ((flags & DisadvArmed) == 0) return;

        ctx.Advantage = Mathf.Clamp(ctx.Advantage - 1, -1, 1);
        owner.SetCounter(this, flags & ~DisadvArmed);
    }

    public override bool ConsumeEnemySkip(Combatant owner) { return Take(owner, EnemySkip); }
    public override bool ConsumeGuaranteedHit(Combatant owner) { return Take(owner, GuaranteedHit); }
    public override bool ConsumeOwnerSkip(Combatant owner) { return Take(owner, OwnerSkip); }

    bool Take(Combatant owner, int flag)
    {
        int flags = owner.GetCounter(this);
        if ((flags & flag) == 0) return false;
        owner.SetCounter(this, flags & ~flag);
        return true;
    }
}