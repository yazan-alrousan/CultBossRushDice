using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runs one fight ON SCREEN: turn order, the roll button, messages, HP bars.
/// It contains no rules: every roll and decision comes from CombatResolver.
/// Player rolls happen when the button is pressed; enemy rolls happen automatically.
/// </summary>
public class BattleManager : MonoBehaviour
{
    [Header("Data (leave empty to use built-in test values)")]
    public BalanceSettings balance;
    [Tooltip("Used only when no run is active (e.g. pressing Play directly in this scene).")]
    public CombatantData defaultPlayer;
    [Tooltip("Used only when RunState.NextEnemy is not set.")]
    public CombatantData defaultEnemy;

    [Header("UI")]
    public Slider enemyBar, playerBar;
    public TMP_Text message;
    public Button rollButton;
    public TMP_Text rollButtonLabel;
    public RectTransform enemyImage;

    [Header("Hooks (augment picker, scene loading...)")]
    public UnityEvent onVictory;
    public UnityEvent onDefeat;
    public event System.Action<bool> RollPrompted;   // true = first roll of a turn
    public event System.Action RollStarted;          // player pressed the roll button

    enum State { Initiative, PlayerAttack, PlayerDamage, PlayerDefense, Busy, Over }
    State state = State.Busy;

    CombatResolver resolver;
    Combatant player, enemy;
    RollContext pendingEnemyAttack;
    AttackOutcome pendingOutcome;

    public Combatant Player { get { return player; } }
    public Combatant Enemy { get { return enemy; } }

    float RevealDelay { get { return resolver.Balance.rollRevealDelay; } }
    float MessageDelay { get { return resolver.Balance.messageDelay; } }
    string EnemyName { get { return enemy.Name.ToUpper(); } }

    // ------------------------------------------------------------------
    void Start()
    {
        resolver = new CombatResolver(balance);

        if (rollButton != null)
        {
            rollButton.onClick.RemoveAllListeners();
            rollButton.onClick.AddListener(OnRollPressed);
        }

        if (!RunState.HasRun) RunState.StartNewRun(defaultPlayer != null ? defaultPlayer : MakeTestPlayer());
        player = RunState.Player;

        CombatantData enemyData = RunState.NextEnemy != null ? RunState.NextEnemy
                                : defaultEnemy != null ? defaultEnemy : MakeTestEnemy();
        enemy = new Combatant(enemyData, false);

        var img = enemyImage != null ? enemyImage.GetComponent<Image>() : null;
        if (img != null && enemyData.sprite != null) img.sprite = enemyData.sprite;

        player.BeginFight();
        enemy.BeginFight();
        CombatEvents.RaiseFightStarted(player, enemy);

        RefreshBars();
        BeginInitiative();
    }

    // ------------------------------------------------------------------
    // Roll button
    // ------------------------------------------------------------------
    void AskForRoll(string label, State next)
    {
        state = next;
        if (rollButtonLabel != null) rollButtonLabel.text = label;
        if (rollButton != null) rollButton.gameObject.SetActive(true);

         bool firstRollOfTurn = next == State.PlayerAttack || next == State.PlayerDefense;
        if (RollPrompted != null) RollPrompted(firstRollOfTurn);
    }

    /// <summary>Hook this to the roll button's OnClick.</summary>
    public void OnRollPressed()
    {
        State pressed = state;
        if (pressed == State.Busy || pressed == State.Over) return;

        state = State.Busy;
        if (RollStarted != null) RollStarted();
        if (rollButton != null) rollButton.gameObject.SetActive(false);

        switch (pressed)
        {
            case State.Initiative: StartCoroutine(DoInitiative()); break;
            case State.PlayerAttack: StartCoroutine(DoPlayerAttack()); break;
            case State.PlayerDamage: StartCoroutine(DoPlayerDamage()); break;
            case State.PlayerDefense: StartCoroutine(DoPlayerDefense()); break;
        }
    }

    // ------------------------------------------------------------------
    // Initiative
    // ------------------------------------------------------------------
    void BeginInitiative()
    {
        Say("ROLL INITIATIVE!");
        AskForRoll("Roll Initiative", State.Initiative);
    }

    IEnumerator DoInitiative()
    {
        var p = resolver.RollInitiative(player, enemy);
        var e = resolver.RollInitiative(enemy, player);
        Say("YOU ROLLED " + Describe(p) + ".  " + EnemyName + " ROLLED " + Describe(e) + ".");
        yield return new WaitForSeconds(RevealDelay + MessageDelay);

        int result = resolver.CompareInitiative(p, e);
        if (result == 0 && resolver.Balance.rerollInitiativeTies)
        {
            Say("TIE! ROLL AGAIN.");
            yield return new WaitForSeconds(MessageDelay);
            BeginInitiative();
            yield break;
        }

        if (result >= 0) PlayerTurn();
        else EnemyTurn();
    }

    // ------------------------------------------------------------------
    // Player attacks
    // ------------------------------------------------------------------
    void PlayerTurn()
    {
        if (CheckFightOver()) return;     // death at the start of our turn (revive happens inside)

        string intro = ExtraTurns.Announcement != null ? ExtraTurns.Announcement + "  " : "";
        ExtraTurns.Announcement = null;

        Say(intro + (enemy.UsesFixedDefense ? "YOUR TURN. BEAT " + enemy.FixedDefense + " TO HIT!" : "YOUR TURN. ATTACK!"));
        AskForRoll("Roll Attack", State.PlayerAttack);
    }

    IEnumerator DoPlayerAttack()
    {
        var atk = resolver.RollAttack(player, enemy);
        var def = resolver.RollDefense(enemy, player);   // null for enemies with fixed defense
        Say("ATTACK: " + Describe(atk) + "   VS   " + EnemyName + " DEFENSE: " + (def != null ? Describe(def) : enemy.FixedDefense.ToString()));
        yield return new WaitForSeconds(RevealDelay);

        var outcome = resolver.ResolveHit(player, enemy, atk, def);
        if (outcome.Hit)
        {
            pendingOutcome = outcome;
            Say(outcome.Crit ? "NATURAL 20! CRITICAL HIT! ROLL DAMAGE (x" + resolver.Balance.critDamageMultiplier + ")" : "HIT! ROLL DAMAGE.");
            AskForRoll("Roll Damage", State.PlayerDamage);
            yield break;
        }

        resolver.ApplyOutcome(outcome);
        Say(outcome.CritFail ? "NATURAL 1! CRITICAL FAIL, YOU MISS." : "BLOCKED!");
        yield return new WaitForSeconds(MessageDelay);
        AfterPlayerAttack();
    }

    IEnumerator DoPlayerDamage()
    {
        var dmg = resolver.RollDamage(pendingOutcome);
        resolver.ApplyOutcome(pendingOutcome);
        RefreshBars();
        Say("DAMAGE: " + Describe(dmg) + ".  " + EnemyName + " TAKES " + pendingOutcome.DamageDealt + "!");
        if (pendingOutcome.DamageDealt > 0 && enemyImage != null) yield return StartCoroutine(Shake());
        yield return new WaitForSeconds(MessageDelay);
        pendingOutcome = null;

        if (CheckFightOver()) yield break;
        AfterPlayerAttack();
    }

    // ------------------------------------------------------------------
    // Enemy attacks
    // ------------------------------------------------------------------
    void EnemyTurn()
    {
        pendingEnemyAttack = resolver.RollAttack(enemy, player);
        if (!player.UsesFixedDefense)
        {
            Say(EnemyName + " ATTACKS: " + Describe(pendingEnemyAttack) + ".  ROLL HIGHER OR EQUAL TO BLOCK!");
            AskForRoll("Roll Defense", State.PlayerDefense);
        }
        else
        {
            state = State.Busy;
            StartCoroutine(DoPlayerDefense());
        }
    }

    void AfterPlayerAttack()
    {
        if (ExtraTurns.Player > 0) { ExtraTurns.Player--; PlayerTurn(); }
        else EnemyTurn();
    }    

    IEnumerator DoPlayerDefense()
    {
        var def = resolver.RollDefense(player, enemy);
        Say(EnemyName + " ATTACK: " + Describe(pendingEnemyAttack) + "   VS   YOUR DEFENSE: " + (def != null ? Describe(def) : player.FixedDefense.ToString()));
        yield return new WaitForSeconds(RevealDelay);

        var outcome = resolver.ResolveHit(enemy, player, pendingEnemyAttack, def);
        if (outcome.Hit)
        {
            var dmg = resolver.RollDamage(outcome);
            resolver.ApplyOutcome(outcome);
            RefreshBars();
            Say((outcome.Crit ? "NATURAL 20! CRITICAL! " : "HIT! ") + "YOU TAKE " + outcome.DamageDealt + " DAMAGE (" + Describe(dmg) + ")");
        }
        else
        {
            resolver.ApplyOutcome(outcome);
            Say(outcome.CritFail ? EnemyName + " ROLLED A NATURAL 1 AND MISSES!" : "BLOCKED!");
        }
        yield return new WaitForSeconds(MessageDelay);

        if (CheckFightOver()) yield break;
        PlayerTurn();
    }

    // ------------------------------------------------------------------
    // End of fight
    // ------------------------------------------------------------------
    bool CheckFightOver()
    {
        if (player.IsDead && player.TryRevive()) RefreshBars();
        if (!enemy.IsDead && !player.IsDead) return false;
        state = State.Over;
        bool won = enemy.IsDead && !player.IsDead;

        player.EndFight(won);
        enemy.EndFight(!won);

        if (won)
        {
            int gold = enemy.Data != null ? enemy.Data.goldReward : 0;
            RunState.AddGold(gold);
            RunState.RecordWin();
            Say("VICTORY! +" + gold + " GOLD");
        }
        else
        {
            Say("YOU DIED...");
        }

        CombatEvents.RaiseFightEnded(player, won);
        if (won) onVictory.Invoke(); else onDefeat.Invoke();
        return true;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    void Say(string text) { if (message != null) message.text = text; }

    void RefreshBars()
    {
        if (enemyBar != null) { enemyBar.maxValue = enemy.MaxHP; enemyBar.value = enemy.CurrentHP; }
        if (playerBar != null) { playerBar.maxValue = player.MaxHP; playerBar.value = player.CurrentHP; }
    }

    /// <summary>"14", "14+2=16", "20 (NAT 20!)", damage "12+3=15 x2=30".</summary>
    string Describe(RollContext r)
    {
        if (r == null) return "-";
        string s = r.Natural.ToString();
        if (r.Bonus != 0) s += (r.Bonus > 0 ? "+" : "") + r.Bonus + "=" + (r.Natural + r.Bonus);
        if (r.Type == RollType.Damage && r.Multiplier != 1f) s += " x" + r.Multiplier + "=" + r.Total;
        if (r.Advantage > 0) s += " [ADV]";
        else if (r.Advantage < 0) s += " [DIS]";
        if (r.RerollCount > 0) s += " [REROLLED]";
        if (r.IsCrit) s += " (NAT 20!)";
        if (r.IsCritFail) s += " (NAT 1!)";
        return s;
    }

    IEnumerator Shake()
    {
        Vector2 start = enemyImage.anchoredPosition;
        for (int i = 0; i < 10; i++)
        {
            enemyImage.anchoredPosition = start + Random.insideUnitCircle * 10f;
            yield return new WaitForSeconds(0.03f);
        }
        enemyImage.anchoredPosition = start;
    }

    // Test values so the scene runs with nothing assigned.
    static CombatantData MakeTestPlayer()
    {
        var d = ScriptableObject.CreateInstance<CombatantData>();
        d.displayName = "You"; d.maxHP = 60; d.usesFixedDefense = false;
        return d;
    }

    static CombatantData MakeTestEnemy()
    {
        var d = ScriptableObject.CreateInstance<CombatantData>();
        d.displayName = "Pig"; d.maxHP = 50; d.usesFixedDefense = true; d.fixedDefense = 10; d.goldReward = 10;
        return d;
    }
}
