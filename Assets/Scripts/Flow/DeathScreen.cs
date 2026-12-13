using UnityEngine;

/// <summary>
/// The "you died" pop-up. Put this on the root of your DeathScreen prefab.
/// Wire your buttons in the Inspector:
///   Restart button   → On Click () → DeathScreen.Restart
///   Main Menu button → On Click () → DeathScreen.MainMenu
/// GameFlow spawns it on top of the fight when the player loses.
/// </summary>
public class DeathScreen : MonoBehaviour
{
    bool clicked;

    void Start()
    {
        Debug.Log("[Death] Death screen shown");
    }

    public void Restart()
    {
        if (clicked) return;            // ignore double clicks
        clicked = true;
        Debug.Log("[Death] Restart clicked");
        Destroy(gameObject);
        GameFlow.Restart();
    }

    public void MainMenu()
    {
        if (clicked) return;
        clicked = true;
        Debug.Log("[Death] Main Menu clicked");
        GameFlow.GoToMainMenu();
    }
}
