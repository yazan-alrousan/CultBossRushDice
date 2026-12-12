using UnityEngine;

/// <summary>What one step of the run is.</summary>
public enum StepKind { Cutscene, Fight, Pick, Shop }

/// <summary>Fight size, shown later on the "Next:" line.</summary>
public enum FightTier { Tutorial, Fodder, Miniboss, Boss }

/// <summary>Which choose-3 a Pick step is.</summary>
public enum PickType { Weapon, BaseAugment, SubAugment, WeaponUpgrade }

/// <summary>
/// One line in RunConfig → Steps. The run plays them top to bottom.
/// Only the fields for the step's Kind matter; the others are ignored.
/// </summary>
[System.Serializable]
public class RunStep
{
    public string title = "New step";
    public StepKind kind = StepKind.Fight;

    [Header("Fight")]
    [Tooltip("Who you fight. Empty = the fight scene's own Default Enemy.")]
    public CombatantData enemy;
    public FightTier tier = FightTier.Fodder;

    [Header("Pick")]
    public PickType pick = PickType.SubAugment;
}
