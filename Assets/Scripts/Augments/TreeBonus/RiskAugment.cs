// Base class for every augment in the RISK tree: +1 to attack and defense rolls each.
public abstract class RiskAugment : Augment
{
    public int treeBonus = 1;

    public override int GetBonus(BonusType type, Combatant owner)
    {
        return (type == BonusType.Attack || type == BonusType.Defense) ? treeBonus : 0;
    }
}