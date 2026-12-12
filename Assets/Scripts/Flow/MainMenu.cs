using UnityEngine;

/// <summary>
/// Put this on the main menu's Canvas.
/// Then on PlayButton → On Click (): drag in the Canvas and pick MainMenu → Play().
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Drag your RunConfig asset here (Assets/Data/RunConfig).")]
    public RunConfig runConfig;

    public void Play()
    {
        Debug.Log("[Menu] Play clicked");
        GameFlow.StartRun(runConfig);
    }
}
