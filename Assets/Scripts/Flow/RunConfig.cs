using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole run in one asset: the player, the list of steps, and what the picks offer.
/// Create: right-click in Assets/Data → Create → Cult Dice → Run Config.
/// Drag the = handle on the left of a step to reorder.
/// </summary>
[CreateAssetMenu(fileName = "RunConfig", menuName = "Cult Dice/Run Config")]
public class RunConfig : ScriptableObject
{
    public CombatantData player;
    public List<RunStep> steps = new List<RunStep>();

    [Header("Death screen")]
    [Tooltip("Your DeathScreen prefab (Restart / Main Menu).")]
    public DeathScreen deathScreenPrefab;

    [Header("Choose-3 panel")]
    [Tooltip("Your PickPanel prefab.")]
    public PickPanel pickPanelPrefab;
    public List<WeaponData> weapons = new List<WeaponData>();
    public List<Augment> baseAugments = new List<Augment>();
    [Tooltip("Offered at the 1st Sub Augment pick in the run.")]
    public List<Augment> subAugments1st = new List<Augment>();
    [Tooltip("Offered at the 2nd Sub Augment pick in the run.")]
    public List<Augment> subAugments2nd = new List<Augment>();
    [Tooltip("Offered at the 3rd (and any later) Sub Augment pick in the run.")]
    public List<Augment> subAugments3rd = new List<Augment>();
    [Tooltip("Weapon upgrades (Brace, ...) from Data/Weapons/<weapon>/Upgrades.")]
    public List<WeaponUpgrade> weaponUpgrades = new List<WeaponUpgrade>();

    [Header("Shop")]
    [Tooltip("Your ShopPanel prefab.")]
    public ShopPanel shopPanelPrefab;
    [Tooltip("Everything the shop can sell. Each shop shows random items from here, one per slot.")]
    public List<ShopItem> shopItems = new List<ShopItem>();
}
