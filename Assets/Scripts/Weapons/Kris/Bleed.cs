using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Kris/Bleed", fileName = "Bleed")]
public class Bleed : WeaponAbility
{
    public int bonus = 2;

    public override int GetDamageBonus() { return bonus; }

    public override string OnHit(AttackOutcome outcome, Combatant owner, Combatant target)
    {
        if (BleedStatus.Active) return null;   // already bleeding: just the normal damage, no tag

        int turns = BleedStatus.BaseDuration;
        foreach (var u in owner.WeaponUpgrades)
            if (u != null) turns += u.GetBleedTurnsBonus();   // Sharpen: +1

        BleedStatus.Apply(turns);
        return "BLEED";
    }
}

public static class BleedStatus
{
    public const int InstantDamage = 5;
    public const int TickDamage = 3;
    public const int BaseDuration = 2;

    public static int TurnsLeft;
    static int duration = BaseDuration;   // set when applied, reused by the refresh
    static bool canTrigger;
    static bool pendingTick;

    public static bool Active { get { return TurnsLeft > 0; } }

    public static void Reset() { TurnsLeft = 0; canTrigger = false; pendingTick = false; duration = BaseDuration; }

    public static void Apply(int turns)
    {
        duration = turns;
        TurnsLeft = turns;
        canTrigger = true;
    }

    public static int StartOfTurn()
    {
        if (!Active || !pendingTick) return 0;
        pendingTick = false;
        return TickDamage;
    }

    public static void OnEnemySkipped()
    {
        if (!Active) return;
        TurnsLeft--;
        if (TurnsLeft <= 0) { TurnsLeft = 0; pendingTick = false; }
    }

    public static int OnEnemyAttack(bool missed)
    {
        if (!Active) return 0;

        TurnsLeft--;
        int damage = 0;

        if (missed)
        {
            if (canTrigger)
            {
                // first miss of this bleed (or of a refreshed bleed): the 5 damage
                canTrigger = false;
                damage = InstantDamage;
                pendingTick = TurnsLeft > 0;      // the 3 only follows if a turn remains
            }
            else
            {
                // a miss after the 5 already happened: refresh the bleed
                TurnsLeft = duration;             // full length again (3 with Sharpen)
                canTrigger = true;                // the next miss deals the 5 again
            }
        }

        if (TurnsLeft <= 0) { TurnsLeft = 0; pendingTick = false; }
        return damage;
    }
}