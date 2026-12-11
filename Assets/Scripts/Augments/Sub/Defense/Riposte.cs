using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Riposte", fileName = "Riposte")]
public class Riposte : DefenseAugment
{
    [Range(0f, 1f)] public float damageFraction = 0.5f;

    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Defender != owner) return;   // only when WE were attacked
        if (outcome.Hit) return;                 // only when the enemy missed

        var attacker = outcome.Attacker;
        if (attacker == null || attacker.IsDead) return;

        // No damage roll exists on a miss, so roll one the same way a real one is made
        int roll = DiceRoller.Roll(DiceRoller.D20, 0) + attacker.GetBonus(BonusType.Damage);
        int dmg = Mathf.Max(1, Mathf.FloorToInt(Mathf.Max(0, roll) * damageFraction));

        attacker.TakeDamage(dmg);
        CombatNotes.Pending = "RIPOSTE! " + dmg + " DAMAGE";
    }
}