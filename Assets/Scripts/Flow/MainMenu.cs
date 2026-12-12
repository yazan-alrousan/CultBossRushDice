using UnityEngine;

/// <summary>
/// Put this on the main menu's Canvas.
/// Then on PlayButton → On Click (): drag in the Canvas and pick MainMenu → Play().
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Drag Assets/Data/Player/PlayerData here.")]
    public CombatantData playerData;

    public void Play()
    {
        Debug.Log("[Menu] Play clicked");
        GameFlow.StartRun(playerData);
    }
}
