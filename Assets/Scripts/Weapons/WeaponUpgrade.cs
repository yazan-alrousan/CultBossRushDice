using UnityEngine;

public abstract class WeaponUpgrade : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    public virtual string OnSkip(Combatant owner) { return null; }                    // Brace
    public virtual int GetDamageBonus(WeaponAbility ability) { return 0; }           // Sharpen
    public virtual int GetBleedTurnsBonus() { return 0; }                            // Sharpen
    public virtual int GetBurnTurnsBonus() { return 0; }   // Engulf
    public virtual int GetRiseStacksBonus() { return 0; }   // Ritual
}