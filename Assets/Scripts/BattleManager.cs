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

    [Header("Roll icon (under the message)")]
    public Image rollIcon;
    public Sprite attackIcon, damageIcon, defenseIcon, mitigationIcon;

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

    enum State { Initiative, PlayerAttack, PlayerDamage, PlayerDefense, PlayerMitigation, Busy, Over }
    State state = State.Busy;

    CombatResolver resolver;
    Combatant player, enemy;
    RollContext pendingEnemyAttack;
    AttackOutcome pendingOutcome;
    AttackOutcome incomingOutcome;   // enemy hit waiting for the player's mitigation roll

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
        FightLog.Begin(player, enemy);
        CombatEvents.RaiseFightStarted(player, enemy);

        RefreshBars();
        BeginInitiative();
    }

    // ------------------------------------------------------------------
    // Roll button
    // ------------------------------------------------------------------
    void ShowRollIcon(State s)
    {
        if (rollIcon == null) return;
        Sprite sprite = null;
        switch (s)
        {
            case State.PlayerAttack:     sprite = attackIcon; break;
            case State.PlayerDamage:     sprite = damageIcon; break;
            case State.PlayerDefense:    sprite = defenseIcon; break;
            case State.PlayerMitigation: sprite = mitigationIcon; break;
        }
        rollIcon.sprite = sprite;
        rollIcon.enabled = sprite != null;
    }

    void HideRollIcon() { if (rollIcon != null) rollIcon.enabled = false; }
    void AskForRoll(string label, State next)
    {
        state = next;
        ShowRollIcon(next);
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
        HideRollIcon();
        if (RollStarted != null) RollStarted();
        if (rollButton != null) rollButton.gameObject.SetActive(false);

        switch (pressed)
        {
            case State.Initiative: StartCoroutine(DoInitiative()); break;
            case State.PlayerAttack: StartCoroutine(DoPlayerAttack()); break;
            case State.PlayerDamage: StartCoroutine(DoPlayerDamage()); break;
            case State.PlayerDefense: StartCoroutine(DoPlayerDefense()); break;
            case State.PlayerMitigation: StartCoroutine(DoPlayerMitigation()); break;
        }
    }

    // ------------------------------------------------------------------
    // Initiative
    // ------------------------------------------------------------------
    void BeginInitiative()
    {
        Say("ROLL INITIATIVE");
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
            Say("DRAW. ROLL AGAIN.");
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
        if (CheckFightOver()) return;
        if (PlayerSkipsTurn()) { StartCoroutine(SkipPlayerTurn()); return; }     // death at the start of our turn (revive happens inside)
        FightLog.Turn(true);

        string intro = ExtraTurns.Announcement != null ? ExtraTurns.Announcement + " " : "";
        ExtraTurns.Announcement = null;

        Say(intro + "YOUR TURN.");
        AskForRoll("Roll Attack", State.PlayerAttack);
    }

    IEnumerator DoPlayerAttack()
    {
        var atk = resolver.RollAttack(player, enemy);
        bool paralyzed = PlayerGuaranteedHit();                                  // enemy can't defend
        bool autoResult = atk.IsCrit || atk.IsCritFail || paralyzed;
        var def = autoResult ? null : resolver.RollDefense(enemy, player);
        var outcome = resolver.ResolveHit(player, enemy, atk, def);
        if (paralyzed) { outcome.Hit = true; outcome.CritFail = false; }         // guaranteed hit, even over a nat 1       // creates 'outcome'

        Say(Describe(atk) + (outcome.Hit ? " HIT" : " MISS") + (paralyzed ? " (PARALYZED)" : ""));
        yield return new WaitForSeconds(RevealDelay);

        if (outcome.Hit)
        {
            pendingOutcome = outcome;
            if (outcome.Crit)
                yield return SayThen("CRITICAL HIT! (x" + resolver.Balance.critDamageMultiplier + ")");
            else
                yield return SayThen("HIT!");                                 // #6, first message
            Say("ROLL DAMAGE");                                               // #6, second message
            AskForRoll("Roll Damage", State.PlayerDamage);
            yield break;
        }

        resolver.ApplyOutcome(outcome);
        if (outcome.CritFail) yield return SayThen("NATURAL 1! CRITICAL FAIL.");
        Say(outcome.CritFail ? "YOU MISS" : "BLOCKED!");                      // #7, second message
        yield return new WaitForSeconds(MessageDelay);
        AfterPlayerAttack();
    }

    IEnumerator DoPlayerDamage()
    {
        var dmg = resolver.RollDamage(pendingOutcome);
        resolver.ApplyOutcome(pendingOutcome);
        RefreshBars();
        string tag = CombatNotes.FinesseTriggered ? " (FINESSE)" : "";
        CombatNotes.FinesseTriggered = false;
        Say(dmg.Total + " DAMAGE" + tag);
        if (pendingOutcome.DamageDealt > 0 && enemyImage != null) yield return StartCoroutine(Shake());
        yield return new WaitForSeconds(MessageDelay);
        if (CombatNotes.Pending != null)
        {
            yield return SayThen(CombatNotes.Pending);
            CombatNotes.Pending = null;
        }
        pendingOutcome = null;

        if (CheckFightOver()) yield break;
        AfterPlayerAttack();
    }

    // ------------------------------------------------------------------
    // Enemy attacks
    // ------------------------------------------------------------------
    void EnemyTurn() { StartCoroutine(EnemyTurnRoutine()); }

    IEnumerator EnemyTurnRoutine()
    {
        if (EnemySkipsTurn())
        {
            yield return SayThen(EnemyName + " PARALYZED");
            PlayerTurn();
            yield break;
        }
        FightLog.Turn(false);
        pendingEnemyAttack = resolver.RollAttack(enemy, player);
        string crip = CombatNotes.CrippleTriggered ? " (CRIPPLED)" : "";
        CombatNotes.CrippleTriggered = false;
        yield return SayThen(EnemyName + " ATTACKS: " + Describe(pendingEnemyAttack) + crip);

        bool autoResult = pendingEnemyAttack.IsCrit || pendingEnemyAttack.IsCritFail;
        if (!player.UsesFixedDefense && !autoResult)
        {
            Say("ROLL DEFENSE");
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
        bool autoResult = pendingEnemyAttack.IsCrit || pendingEnemyAttack.IsCritFail;
        var def = autoResult ? null : resolver.RollDefense(player, enemy);
        var outcome = resolver.ResolveHit(enemy, player, pendingEnemyAttack, def);
        bool forced = PlayerForcesMiss();
        if (forced) { outcome.Hit = false; outcome.Crit = false; }

        if (!autoResult)
        {
            string defText = def != null ? Describe(def) : player.FixedDefense.ToString();
            string par = CombatNotes.ParalyzeSelf ? " (PARALYZED)" : "";
            CombatNotes.ParalyzeSelf = false;
            Say(defText + (outcome.Hit ? " HIT" : " DODGED") + par);
            yield return new WaitForSeconds(RevealDelay);
        }

        if (outcome.Hit)
        {
            resolver.RollDamage(outcome);

            if (PlayerCanMitigate())
            {
                // Pause here: the player must press the button to roll mitigation
                incomingOutcome = outcome;
                yield return SayThen(outcome.Crit ? "CRITICAL HIT" : "HIT");        // #11
                yield return SayThen(outcome.DamageRoll.Total + " DAMAGE");
                Say("ROLL MITIGATION");
                AskForRoll("Roll Mitigation", State.PlayerMitigation);
                yield break;
            }

            FinishEnemyHit(outcome);
        }
        else
        {
            resolver.ApplyOutcome(outcome);
            Say(forced ? "VANISH" : outcome.CritFail ? "NATURAL 1. MISS" : "BLOCKED");   // #12
            if (CombatNotes.Pending != null)                                              // #13
            {
                yield return SayThen(message.text);
                Say(CombatNotes.Pending);
                CombatNotes.Pending = null;
                RefreshBars();
            }
        }
        yield return new WaitForSeconds(MessageDelay);

        if (CheckFightOver()) yield break;
        PlayerTurn();
    }

    IEnumerator DoPlayerMitigation()
    {
        var outcome = incomingOutcome;
        var roll = resolver.RollMitigation(outcome);   // augments (heal) react here, before damage lands
        RefreshBars();

        string note = "";
        if (CombatNotes.Pending != null) { note = CombatNotes.Pending; CombatNotes.Pending = null; }
        yield return SayThen(outcome.Mitigation + " BLOCKED");                       // #14
        if (note != "") yield return SayThen(note);

        FinishEnemyHit(outcome);
        incomingOutcome = null;
        yield return new WaitForSeconds(MessageDelay);

        if (CheckFightOver()) yield break;
        PlayerTurn();
    }

    void FinishEnemyHit(AttackOutcome outcome)
    {
        resolver.ApplyOutcome(outcome);
        RefreshBars();
        Say("YOU TAKE " + outcome.DamageDealt + " DAMAGE");                          // #15
    }

    bool PlayerForcesMiss()
    {
        foreach (var a in new System.Collections.Generic.List<Augment>(player.Inventory.All()))
            if (a.ConsumeGuaranteedDodge(player)) return true;
        return false;
    }

    bool EnemySkipsTurn()
    {
        foreach (var a in new System.Collections.Generic.List<Augment>(player.Inventory.All()))
            if (a.ConsumeEnemySkip(player)) return true;
        return false;
    }

    bool PlayerGuaranteedHit()
    {
        foreach (var a in new System.Collections.Generic.List<Augment>(player.Inventory.All()))
            if (a.ConsumeGuaranteedHit(player)) return true;
        return false;
    }

    bool PlayerSkipsTurn()
    {
        foreach (var a in new System.Collections.Generic.List<Augment>(player.Inventory.All()))
            if (a.ConsumeOwnerSkip(player)) return true;
        return false;
    }

    IEnumerator SkipPlayerTurn()
    {
        yield return SayThen("PARALYZED");
        EnemyTurn();
    }
    bool PlayerCanMitigate()
    {
        foreach (var a in player.Inventory.All())
            if (a.OffersMitigation(player)) return true;
        return false;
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
            Say("VICTORY\n+" + gold + " GOLD");                                      // #16
        }
        else
        {
            Say("YOU DIED");                                                         // #17
        }

        FightLog.End(won);

        CombatEvents.RaiseFightEnded(player, won);
        if (won) onVictory.Invoke(); else onDefeat.Invoke();
        return true;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    void Say(string text) { FightLog.Message(text); if (message != null) message.text = text; }
    IEnumerator SayThen(string text)
    {
        Say(text);
        yield return new WaitForSeconds(MessageDelay);
    }

    void RefreshBars()
    {
        if (enemyBar != null) { enemyBar.maxValue = enemy.MaxHP; enemyBar.value = enemy.CurrentHP; }
        if (playerBar != null) { playerBar.maxValue = player.MaxHP; playerBar.value = player.CurrentHP; }
    }

    /// <summary>Minimal roll text: "14", "14 +5", "14 ADV", "14 DISADV", "14 REROLL".</summary>
    string Describe(RollContext r)
    {
        if (r == null) return "-";
        string s = r.Natural.ToString();
        if (r.Bonus != 0) s += " " + (r.Bonus > 0 ? "+" : "") + r.Bonus;
        if (r.Advantage > 0) s += " ADV";
        else if (r.Advantage < 0) s += " DISADV";
        if (r.RerollCount > 0) s += " REROLL";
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