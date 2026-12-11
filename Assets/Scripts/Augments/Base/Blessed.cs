using UnityEngine;

[CreateAssetMenu(menuName = "Cult Dice/Augments/Blessed", fileName = "Blessed")]
public class Blessed : Augment
{
    public int attackBonus = 5;

    public override int GetBonus(BonusType type, Combatant owner)
    {
        return type == BonusType.Attack ? attackBonus : 0;   // +5 to attack rolls only
    }
}