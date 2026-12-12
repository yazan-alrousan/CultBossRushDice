using UnityEngine;

// Base class for weapon upgrades (Brace, Sharpen...).
public abstract class WeaponUpgrade : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    // Flat bonus added to every damage roll made with this weapon.
    public virtual int GetDamageBonus() { return 0; }

    // Called when the player skips their attack turn. Return a message to show, or null.
    public virtual string OnSkip(Combatant owner) { return null; }
}