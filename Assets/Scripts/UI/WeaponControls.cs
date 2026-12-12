using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ability switch (two buttons) above the roll button + skip button in the top left.
// Keys 1 and 2 also select the ability.
public class WeaponControls : MonoBehaviour
{
    public BattleManager battle;

    [Header("Ability switch")]
    public GameObject switchRoot;        // parent holding both ability buttons
    public Button ability1Button;
    public Button ability2Button;

    [Header("Skip")]
    public Button skipButton;

    [Header("Look")]
    public Color selectedColor = Color.white;
    public Color unselectedColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    bool switchVisible;

    void Awake()
    {
        // Awake, not Start, so we're subscribed before BattleManager.Start asks for the first roll
        battle.PromptChanged += OnPromptChanged;
        battle.AbilityChanged += OnAbilityChanged;

        ability1Button.onClick.AddListener(() => battle.SelectAbility(0));
        ability2Button.onClick.AddListener(() => battle.SelectAbility(1));
        skipButton.onClick.AddListener(battle.SkipTurn);

        OnPromptChanged(false, false);
        OnAbilityChanged(0);
    }

    void Update()
    {
        if (!switchVisible || Keyboard.current == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
            battle.SelectAbility(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
            battle.SelectAbility(1);
    }

    void OnDestroy()
    {
        if (battle == null) return;
        battle.PromptChanged -= OnPromptChanged;
        battle.AbilityChanged -= OnAbilityChanged;
    }

    void OnPromptChanged(bool showSwitch, bool showSkip)
    {
        switchVisible = showSwitch;
        switchRoot.SetActive(showSwitch);
        skipButton.gameObject.SetActive(showSkip);
    }

    void OnAbilityChanged(int selected)
    {
        Tint(ability1Button, selected == 0);
        Tint(ability2Button, selected == 1);
    }

    void Tint(Button b, bool on)
    {
        if (b.targetGraphic != null) b.targetGraphic.color = on ? selectedColor : unselectedColor;
    }
}