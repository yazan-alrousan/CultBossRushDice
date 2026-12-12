using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameFlow
{
    public const string MainMenuScene = "MainMenu";
    public const string FightScene = "TutorialFight";

    static RunConfig config;
    static int stepIndex = -1;

    public static RunStep CurrentStep
    {
        get { return config != null && stepIndex >= 0 && stepIndex < config.steps.Count ? config.steps[stepIndex] : null; }
    }

    public static void StartRun(RunConfig runConfig)
    {
        if (runConfig == null) { Debug.LogError("[Flow] No RunConfig on the MainMenu component."); return; }
        config = runConfig;
        stepIndex = -1;
        Debug.Log("[Flow] StartRun with " + config.steps.Count + " steps. Player: " + (config.player != null ? config.player.name : "none (test values)"));
        RunState.StartNewRun(config.player);
        NextStep();
    }

    public static void NextStep()
    {
        stepIndex++;
        var step = CurrentStep;
        if (step == null)
        {
            Debug.Log("[Flow] No steps left. Run complete!");
            LoadScene(MainMenuScene);
            return;
        }

        Debug.Log("[Flow] STEP " + stepIndex + ": " + step.kind + " '" + step.title + "'");

        switch (step.kind)
        {
            case StepKind.Fight:
                RunState.NextEnemy = step.enemy;
                Debug.Log("[Flow] Enemy: " + (step.enemy != null ? step.enemy.displayName + " (" + step.enemy.maxHP + " HP)" : "none set, using the fight scene's Default Enemy"));
                LoadScene(FightScene);
                break;

            case StepKind.Pick:
                ShowPick(step);
                break;

            default:
                Debug.Log("[Flow] (" + step.kind + " screens come in a later step, skipping)");
                NextStep();
                break;
        }
    }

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

    public static void FightWon()
    {
        Debug.Log("[Flow] Fight WON. HP " + RunState.Player.CurrentHP + "/" + RunState.Player.MaxHP + ", gold " + RunState.Gold);
        NextStep();
    }

    public static void FightLost()
    {
        Debug.Log("[Flow] Fight LOST.");
        RunState.EndRun();
        LoadScene(MainMenuScene);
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