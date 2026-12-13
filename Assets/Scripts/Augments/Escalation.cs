using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Enemy/Escalation", fileName = "Escalation")]
public class Escalation : Augment
{
    public int attacksPerStep = 3;
    public int bonusPerStep = 1;

    // Counter = enemy attacks made this fight
    public override int GetBonus(BonusType type, Combatant owner)
    {
        bool applies = type == BonusType.Attack || type == BonusType.Damage || type == BonusType.Initiative;
        return applies ? (owner.GetCounter(this) / attacksPerStep) * bonusPerStep : 0;
    }

    public override void OnAttackResolved(AttackOutcome outcome, Combatant owner)
    {
        if (outcome.Attacker == owner) owner.SetCounter(this, owner.GetCounter(this) + 1);
    }
}