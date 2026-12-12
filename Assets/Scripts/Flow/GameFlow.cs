using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// STEP 2: plays RunConfig → Steps top to bottom.
/// Fight steps load the fight scene with that step's enemy.
/// Cutscene / Pick / Shop steps aren't built yet, so for now they're logged and skipped.
/// After the last step → back to the Main Menu.
/// Static, so it survives scene loads.
/// </summary>
public static class GameFlow
{
    // Scene names: must match the scene files AND be in File → Build Profiles → Scene List.
    public const string MainMenuScene = "MainMenu";
    public const string FightScene = "TutorialFight";

    static RunConfig config;
    static int stepIndex = -1;

    public static RunStep CurrentStep
    {
        get { return config != null && stepIndex >= 0 && stepIndex < config.steps.Count ? config.steps[stepIndex] : null; }
    }

    /// <summary>Called by the main menu's Play button (through MainMenu.Play).</summary>
    public static void StartRun(RunConfig runConfig)
    {
        if (runConfig == null) { Debug.LogError("[Flow] No RunConfig on the MainMenu component."); return; }
        config = runConfig;
        stepIndex = -1;
        Debug.Log("[Flow] StartRun with " + config.steps.Count + " steps. Player: " + (config.player != null ? config.player.name : "none (test values)"));
        RunState.StartNewRun(config.player);     // fresh HP, 0 gold, empty inventory
        NextStep();
    }

    /// <summary>Go to the next step in the list.</summary>
    public static void NextStep()
    {
        stepIndex++;
        var step = CurrentStep;
        if (step == null)
        {
            Debug.Log("[Flow] No steps left. Run complete!");
            LoadScene(MainMenuScene);            // Step 6 replaces this with the thank-you screen
            return;
        }

        Debug.Log("[Flow] STEP " + stepIndex + ": " + step.kind + " '" + step.title + "'");

        switch (step.kind)
        {
            case StepKind.Fight:
                RunState.NextEnemy = step.enemy;  // BattleManager reads this when the scene starts
                Debug.Log("[Flow] Enemy: " + (step.enemy != null ? step.enemy.displayName + " (" + step.enemy.maxHP + " HP)" : "none set, using the fight scene's Default Enemy"));
                LoadScene(FightScene);
                break;

            default:
                Debug.Log("[Flow] (" + step.kind + " screens come in a later step, skipping)");
                NextStep();
                break;
        }
    }

    /// <summary>Called by FightEnd when BattleManager says the player won.</summary>
    public static void FightWon()
    {
        Debug.Log("[Flow] Fight WON. HP " + RunState.Player.CurrentHP + "/" + RunState.Player.MaxHP + ", gold " + RunState.Gold);
        NextStep();
    }

    /// <summary>Called by FightEnd when BattleManager says the player lost.</summary>
    public static void FightLost()
    {
        Debug.Log("[Flow] Fight LOST.");
        RunState.EndRun();
        LoadScene(MainMenuScene);                // Step 6 replaces this with the death screen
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
