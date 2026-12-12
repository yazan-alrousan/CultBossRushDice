using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Weapons/Kris/Bleed", fileName = "Bleed")]
public class Bleed : WeaponAbility
{
    public int bonus = 2;

    public override int GetDamageBonus() { return bonus; }

    public override string OnHit(AttackOutcome outcome, Combatant owner, Combatant target)
    {
        BleedStatus.Apply();
        return "BLEED";
    }
}

// Bleed status on the enemy. Static, like ExtraTurns. One enemy per fight.
public static class BleedStatus
{
    public const int InstantDamage = 5;
    public const int TickDamage = 3;
    public const int Duration = 2;     // enemy attack turns

    public static int TurnsLeft;
    static bool canTrigger;    // the 5 damage is available (reset whenever the bleed is applied or refreshed)
    static bool pendingTick;   // the 5 happened, so the 3 is due at the start of the next turn

    public static bool Active { get { return TurnsLeft > 0; } }

    public static void Reset() { TurnsLeft = 0; canTrigger = false; pendingTick = false; }

    public static void Apply()
    {
        TurnsLeft = Duration;
        canTrigger = true;
    }

    // Start of an enemy turn, before it attacks. Returns the 3 damage, or 0.
    public static int StartOfTurn()
    {
        if (!Active || !pendingTick) return 0;
        pendingTick = false;
        return TickDamage;
    }

    // The enemy was paralyzed: the turn is used up, but nothing can be missed.
    public static void OnEnemySkipped()
    {
        if (!Active) return;
        TurnsLeft--;
        if (TurnsLeft <= 0) { TurnsLeft = 0; pendingTick = false; }
    }

    // After the enemy's attack resolves. Returns the instant 5 damage, or 0.
    public static int OnEnemyAttack(bool missed)
    {
        if (!Active) return 0;

        TurnsLeft--;
        int damage = 0;

        if (missed)
        {
            if (canTrigger)
            {
                canTrigger = false;
                damage = InstantDamage;
                pendingTick = TurnsLeft > 0;      // the 3 only follows if a turn remains
            }
            else if (TurnsLeft == 0)
            {
                TurnsLeft = Duration;             // missed on the last turn again: refresh
                canTrigger = true;
            }
        }

        if (TurnsLeft <= 0) { TurnsLeft = 0; pendingTick = false; }
        return damage;
    }
}