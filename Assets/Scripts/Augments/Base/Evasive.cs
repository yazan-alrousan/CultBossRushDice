using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Evasive", fileName = "Evasive")]
public class Evasive : Augment
{
    public int defenseBonus = 5;

    public override int GetBonus(BonusType type, Combatant owner)
    {
        return type == BonusType.Defense ? defenseBonus : 0;   // +5 to defense rolls only
    }
}