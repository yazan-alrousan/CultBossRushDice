using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole run in one asset: the player and the list of steps.
/// Create: right-click in Assets/Data → Create → Cult Dice → Run Config.
/// Drag the = handle on the left of a step to reorder.
/// </summary>
[CreateAssetMenu(fileName = "RunConfig", menuName = "Cult Dice/Run Config")]
public class RunConfig : ScriptableObject
{
    public CombatantData player;
    public List<RunStep> steps = new List<RunStep>();
}
