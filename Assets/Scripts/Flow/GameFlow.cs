using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// STEP 1: the simplest possible run.
/// Main Menu → Play → fight scene → (win or lose) → back to the Main Menu.
/// Static, so it survives scene loads. Later steps add the full step list.
/// </summary>
public static class GameFlow
{
    // Scene names: must match the scene files AND be in File → Build Profiles → Scene List.
    public const string MainMenuScene = "MainMenu";
    public const string FightScene = "TutorialFight";

    /// <summary>Called by the main menu's Play button (through MainMenu.Play).</summary>
    public static void StartRun(CombatantData playerData)
    {
        Debug.Log("[Flow] StartRun. Player data: " + (playerData != null ? playerData.name : "none (test values)"));
        RunState.StartNewRun(playerData);     // fresh HP, 0 gold, empty inventory
        RunState.NextEnemy = null;            // null = the fight scene uses its own Default Enemy
        LoadScene(FightScene);
    }

    /// <summary>Called by FightEnd when BattleManager says the player won.</summary>
    public static void FightWon()
    {
        Debug.Log("[Flow] Fight WON. HP " + RunState.Player.CurrentHP + "/" + RunState.Player.MaxHP + ", gold " + RunState.Gold);
        LoadScene(MainMenuScene);             // Step 2 replaces this with "go to the next step"
    }

    /// <summary>Called by FightEnd when BattleManager says the player lost.</summary>
    public static void FightLost()
    {
        Debug.Log("[Flow] Fight LOST.");
        RunState.EndRun();
        LoadScene(MainMenuScene);             // Step 6 replaces this with the death screen
    }

    public static void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("[Flow] Scene '" + sceneName + "' is not in File → Build Profiles → Scene List.");
            return;
        }
        Debug.Log("[Flow] Loading scene '" + sceneName + "'");
        SceneManager.LoadScene(sceneName);
    }
}
