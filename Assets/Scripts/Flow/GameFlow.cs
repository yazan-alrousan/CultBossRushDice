using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// STEP 5: plays RunConfig → Steps top to bottom.
/// Fight steps load the fight scene with that step's enemy.
/// Pick steps pop up the choose-3 panel on top of the current scene.
/// Cutscene / Shop steps aren't built yet, so for now they're logged and skipped.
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

            case StepKind.Pick:
                ShowPick(step);
                break;

            case StepKind.Shop:
                ShowShop(step);
                break;

            default:
                Debug.Log("[Flow] (" + step.kind + " screens come in a later step, skipping)");
                NextStep();
                break;
        }
    }

    /// <summary>Spawn the choose-3 panel on top of whatever scene is showing.</summary>
    static void ShowPick(RunStep step)
    {
        if (config.pickPanelPrefab == null)
        {
            Debug.LogError("[Flow] RunConfig → Pick Panel Prefab is empty. Skipping the pick.");
            NextStep();
            return;
        }
        var panel = Object.Instantiate(config.pickPanelPrefab);
        if (!panel.Show(step.pick, config))
        {
            Debug.LogWarning("[Flow] Nothing to offer for " + step.pick + " (its list on RunConfig is empty). Skipping.");
            Object.Destroy(panel.gameObject);
            NextStep();
        }
    }

    /// <summary>Spawn the shop on top of whatever scene is showing.</summary>
    static void ShowShop(RunStep step)
    {
        if (config.shopPanelPrefab == null)
        {
            Debug.LogError("[Flow] RunConfig → Shop Panel Prefab is empty. Skipping the shop.");
            NextStep();
            return;
        }
        var shop = Object.Instantiate(config.shopPanelPrefab);
        if (!shop.Show(string.IsNullOrEmpty(step.title) ? "SHOP" : step.title, config.shopItems))
        {
            Debug.LogWarning("[Flow] Shop has nothing to sell (RunConfig → Shop Items is empty). Skipping.");
            Object.Destroy(shop.gameObject);
            NextStep();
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
        Debug.Log("[Flow] Fight LOST at step " + stepIndex + ".");
        if (config == null || config.deathScreenPrefab == null)
        {
            Debug.LogError("[Flow] RunConfig → Death Screen Prefab is empty. Going to the Main Menu instead.");
            GoToMainMenu();
            return;
        }
        Object.Instantiate(config.deathScreenPrefab);     // pops up over the fight
    }

    /// <summary>Death screen → Restart. New run (full HP, no augments) starting at the weapon pick. The intro is skipped.</summary>
    public static void Restart()
    {
        if (config == null) { Debug.LogError("[Flow] Restart: no run to restart. Going to the Main Menu."); GoToMainMenu(); return; }
        int start = RestartIndex();
        Debug.Log("[Flow] RESTART: new run from step " + start + " ('" + config.steps[start].title + "'), intro skipped");
        RunState.StartNewRun(config.player);
        stepIndex = start - 1;                             // NextStep adds 1
        NextStep();
    }

    /// <summary>Death screen → Main Menu.</summary>
    public static void GoToMainMenu()
    {
        Debug.Log("[Flow] Run ended, back to the Main Menu");
        RunState.EndRun();
        config = null;
        stepIndex = -1;
        LoadScene(MainMenuScene);
    }

    /// <summary>The first Weapon pick in the step list. If there is none, the first step that isn't a cutscene.</summary>
    static int RestartIndex()
    {
        for (int i = 0; i < config.steps.Count; i++)
            if (config.steps[i].kind == StepKind.Pick && config.steps[i].pick == PickType.Weapon) return i;
        for (int i = 0; i < config.steps.Count; i++)
            if (config.steps[i].kind != StepKind.Cutscene) return i;
        return 0;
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
