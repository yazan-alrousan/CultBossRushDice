using UnityEngine;

/// <summary>
/// Global combat numbers. Make ONE in Data/Balance.
/// Create: right-click → Create → Cult Dice → Balance Settings.
/// </summary>
[CreateAssetMenu(fileName = "BalanceSettings", menuName = "Cult Dice/Balance Settings")]
public class BalanceSettings : ScriptableObject
{
    [Header("Crits (attack rolls only)")]
    [Tooltip("Natural 20 on an attack: always hits and damage is multiplied by this.")]
    public float critDamageMultiplier = 2f;

    [Header("Initiative")]
    [Tooltip("If both sides tie on initiative, roll again. If off, the player goes first.")]
    public bool rerollInitiativeTies = true;

    [Header("Pacing (seconds)")]
    public float rollRevealDelay = 1.0f;
    public float messageDelay = 1.0f;

    /// <summary>Used when no asset is assigned, so scenes still run.</summary>
    public static BalanceSettings CreateDefault()
    {
        var b = CreateInstance<BalanceSettings>();
        b.name = "BalanceSettings (default)";
        return b;
    }
}
