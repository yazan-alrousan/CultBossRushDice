using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RunConfig", menuName = "Cult Dice/Run Config")]
public class RunConfig : ScriptableObject
{
    public CombatantData player;
    public List<RunStep> steps = new List<RunStep>();

    [Header("Choose-3 panel")]
    [Tooltip("Your PickPanel prefab.")]
    public PickPanel pickPanelPrefab;
    public List<WeaponData> weapons = new List<WeaponData>();
    public List<Augment> baseAugments = new List<Augment>();
    public List<Augment> subAugments1st = new List<Augment>();

    public List<Augment> subAugments2nd = new List<Augment>();

    public List<Augment> subAugments3rd = new List<Augment>();
    [Tooltip("Weapon upgrades (Brace, ...) from Data/Weapons/<weapon>/Upgrades.")]
    public List<WeaponUpgrade> weaponUpgrades = new List<WeaponUpgrade>();
}