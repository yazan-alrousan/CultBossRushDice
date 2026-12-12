using UnityEngine;

/// <summary>
/// A weapon. damageBonus is added to every damage roll; abilities and upgrades add on top.
/// Create: right-click in Data/Weapons → Create → Cult Dice → Weapon.
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Cult Dice/Weapon")]
public class WeaponData : ScriptableObject
{
    public string displayName = "Fists";
    public Sprite icon;

    [Tooltip("Added to every damage roll: damage = d20 + this.")]
    public int damageBonus = 0;

    public WeaponAbility primary;     // ability 1 (the normal attack)
    public WeaponAbility secondary;   // ability 2
    public WeaponUpgrade[] startingUpgrades;

    [Tooltip("Upgrades the player starts with. For testing; later the reward screen adds them.")]

    public WeaponAbility GetAbility(int index) { return index == 0 ? primary : secondary; }
}