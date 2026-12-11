using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Starting numbers for anyone who fights: the player, normal enemies and bosses.
/// Create: right-click → Create → Cult Dice → Combatant.
///
/// PLAYER: set Max HP and a weapon, leave every bonus at 0 (player bonuses come from augments).
/// ENEMIES: tick Uses Fixed Defense, set Fixed Defense, and give them bonuses if they need them.
/// </summary>
[CreateAssetMenu(fileName = "NewCombatant", menuName = "Cult Dice/Combatant")]
public class CombatantData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Pig";
    public Sprite sprite;

    [Header("Health")]
    public int maxHP = 30;

    [Header("Defense")]
    [Tooltip("Enemies: ON (attacks must beat Fixed Defense). Player: OFF (rolls d20 to defend).")]
    public bool usesFixedDefense = true;
    [Tooltip("The number an attack must be HIGHER than to hit. Ties are blocked.")]
    public int fixedDefense = 12;

    [Header("Monster bonuses (leave at 0 for the player)")]
    public int initiativeBonus = 0;
    public int attackBonus = 0;
    public int defenseBonus = 0;
    public int damageBonus = 0;

    [Header("Weapon (adds to the damage roll)")]
    public WeaponData weapon;

    [Header("Rewards (enemies only)")]
    public int goldReward = 10;

    [Header("Augments this fighter always has (boss special rules)")]
    public List<Augment> startingAugments = new List<Augment>();

    public int GetBaseBonus(BonusType type)
    {
        switch (type)
        {
            case BonusType.Initiative: return initiativeBonus;
            case BonusType.Attack: return attackBonus;
            case BonusType.Defense: return defenseBonus;
            case BonusType.Damage: return damageBonus;
            default: return 0;
        }
    }
}
