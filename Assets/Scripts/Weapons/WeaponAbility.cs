using UnityEngine;

// Base class for every weapon ability (primary / secondary).
public abstract class WeaponAbility : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    // Flat bonus this ability adds to the damage roll.
    public virtual int GetDamageBonus() { return 0; }

    // Called after the damage was applied. Return a short tag for the damage message, e.g. "BLEED", or null.
    public virtual string OnHit(AttackOutcome outcome, Combatant owner, Combatant target) { return null; }
}