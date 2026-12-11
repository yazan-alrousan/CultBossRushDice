using UnityEngine;

// Base class for every augment in the OFFENSE tree (not Blessed, the base augment).
// Each one the player owns adds +2 to attack rolls. Because core sums GetBonus over the
// whole inventory, the bonus stacks automatically as more offense augments are taken.
public abstract class OffenseAugment : Augment
{
    public int treeAttackBonus = 2;

    public override int GetBonus(BonusType type, Combatant owner)
    {
        return type == BonusType.Attack ? treeAttackBonus : 0;
    }
}