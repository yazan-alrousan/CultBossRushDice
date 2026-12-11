using UnityEngine;

/// <summary>
/// A weapon class. A weapon only adds a flat bonus to the damage roll (d20 + bonus).
/// Create: right-click in Data/Weapons → Create → Cult Dice → Weapon.
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Cult Dice/Weapon")]
public class WeaponData : ScriptableObject
{
    public string displayName = "Fists";
    public Sprite icon;

    [Tooltip("Added to every damage roll: damage = d20 + this.")]
    public int damageBonus = 0;
}
