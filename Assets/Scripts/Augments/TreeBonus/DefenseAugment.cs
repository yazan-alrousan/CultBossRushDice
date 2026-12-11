public abstract class DefenseAugment : Augment
{
    public int treeDefenseBonus = 2;

    public override int GetBonus(BonusType type, Combatant owner)
    {
        return type == BonusType.Defense ? treeDefenseBonus : 0;
    }
}