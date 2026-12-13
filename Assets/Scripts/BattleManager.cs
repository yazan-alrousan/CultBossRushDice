using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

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

    [Header("Logs above the health bar")]
    public TMP_Text critLog;
    public TMP_Text diceLog;
    public TMP_Text riseLog;

    [Header("Hooks (augment picker, scene loading...)")]
    public UnityEvent onVictory;
    public UnityEvent onDefeat;

    // ---- events ----
    public event System.Action<bool> RollPrompted;           // true = first roll of a turn
    public event System.Action RollStarted;                  // player pressed the roll button
    public event System.Action<bool, bool> PromptChanged;    // (show ability switch, show skip button)
    public event System.Action<int> AbilityChanged;          // 0 = primary, 1 = secondary
    public event System.Action<int> DiceRolled;              // the natural die of a player roll

    // ---- weapon abilities ----
    public int SelectedAbility { get; private set; }         // 0 = primary, 1 = secondary
    int lockedAbility;                                       // the ability chosen when Roll Attack was pressed
    public int skipCooldownTurns = 3;                        // you can skip once every 3 attack turns
    int skipCooldown;                                        // attack turns left before Skip is available again
    bool loopEndPending;   // the enemy attacked, so the turn loop ends when the player's turn starts
    bool rollBlocked;                                        // true while the Risktaker prompt is waiting for a choice

    public void SetRollBlocked(bool blocked)
    {
        rollBlocked = blocked;
        if (rollButton != null) rollButton.interactable = !blocked;
    }

    public void UseConsumable(int index)
    {
        if (state == State.Busy || state == State.Over) return;   // only while a roll is being asked for

        string msg = ConsumableInventory.Use(index, player);
        if (msg == null) return;

        RefreshBars();
        StartCoroutine(ConsumableMessage(msg));
    }

    IEnumerator ConsumableMessage(string msg)
    {
        string previous = message != null ? message.text : "";
        Say(msg);
        yield return new WaitForSeconds(MessageDelay);
        if (message != null && message.text == msg) Say(previous);   // restore the prompt unless something else was said
    }

    public void SelectAbility(int index)
    {
        SelectedAbility = Mathf.Clamp(index, 0, 1);
        if (AbilityChanged != null) AbilityChanged(SelectedAbility);
    }

    /// <summary>Hooked to the skip button. Only works while it is time to roll an attack.</summary>
    public void SkipTurn()
    {
        if (state != State.PlayerAttack) return;
        if (skipCooldown > 0) return;                 // still on cooldown

        skipCooldown = skipCooldownTurns;             // start the cooldown
        state = State.Busy;
        HideRollIcon();
        if (RollStarted != null) RollStarted();       // slides the Risktaker prompt away
        if (PromptChanged != null) PromptChanged(false, false);
        if (rollButton != null) rollButton.gameObject.SetActive(false);
        StartCoroutine(SkipRoutine());
    }

    IEnumerator SkipRoutine()
    {
        yield return SayThen("SKIP");
        foreach (var u in player.WeaponUpgrades)
        {
            if (u == null) continue;                  // empty slot in Starting Upgrades
            string note = u.OnSkip(player);           // Brace, Immolate
            if (note != null) yield return SayThen(note);
        }
        RefreshBars();
        if (CheckFightOver()) yield break;   // Offering can kill you (Indomitable still revives)
        AfterPlayerAttack();
    }

    // ---- state ----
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
        skipCooldown = 0;
        ConsumableInventory.ResetFight(player);
        RiseStatus.Reset();
        KarmicDice.Reset();
        BleedStatus.Reset();
        BurnStatus.Reset();
        FogStatus.Reset();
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

        // Ability switch and skip button only appear on the attack prompt
        bool attackPrompt = next == State.PlayerAttack;
        if (PromptChanged != null) PromptChanged(attackPrompt, attackPrompt && skipCooldown == 0);

        RefreshCritLog();
        RefreshRiseLog();
    }

    /// <summary>Hook this to the roll button's OnClick.</summary>
    public void OnRollPressed()
    {
        State pressed = state;
        if (pressed == State.Busy || pressed == State.Over) return;
        if (rollBlocked) return;

        state = State.Busy;
        if (PromptChanged != null) PromptChanged(false, false);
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
        RaiseDice(p); yield return DiceWait(); ShowDice("INITIATIVE", p);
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
        if (loopEndPending) { loopEndPending = false; ConsumableInventory.EndLoop(); }
        if (CheckFightOver()) return;     // death at the start of our turn (revive happens inside)
        if (PlayerSkipsTurn()) { StartCoroutine(SkipPlayerTurn()); return; }
        FightLog.Turn(true);
        if (player.OfferingAttacks > 0)
        {
            ExtraTurns.Player += player.OfferingAttacks;   // the extra attack(s) after this one
            player.OfferingAttacks = 0;
        }
        if (player.SpeedAttacks > 0)
        {
            ExtraTurns.Player += player.SpeedAttacks;   // stacks with Indomitable and Offering
            player.SpeedAttacks = 0;
        }

        string intro = ExtraTurns.Announcement != null ? ExtraTurns.Announcement + " " : "";
        ExtraTurns.Announcement = null;

        Say(intro + "YOUR TURN.");
        AskForRoll("Roll Attack", State.PlayerAttack);
    }

    IEnumerator DoPlayerAttack()
    {
        lockedAbility = SelectedAbility;

        CombatNotes.AttackSources.Clear();
        var atk = resolver.RollAttack(player, enemy);
        RaiseDice(atk); yield return DiceWait(); ShowDice("ATTACK", atk);
        bool immolate = player.ImmolateActive;   // guaranteed crit
        player.ImmolateActive = false;           // used up by this attack
        bool paralyzed = PlayerGuaranteedHit();
        bool autoResult = atk.IsCrit || atk.IsCritFail || paralyzed || immolate;
        var def = autoResult ? null : resolver.RollDefense(enemy, player);
        var outcome = resolver.ResolveHit(player, enemy, atk, def);
        if (paralyzed) { outcome.Hit = true; outcome.CritFail = false; }
        if (immolate) { outcome.Hit = true; outcome.Crit = true; outcome.CritFail = false; }

        Say(DescribeAttack(atk) + " ATTACK ROLL" + (paralyzed ? " (PARALYZED)" : "") + (immolate ? " (IMMOLATE)" : ""));
        yield return new WaitForSeconds(RevealDelay);

        if (outcome.Hit)
        {
            pendingOutcome = outcome;
            yield return SayThen(outcome.Crit ? "CRITICAL HIT (x" + resolver.Balance.critDamageMultiplier + ")" : "HIT");
            Say("ROLL DAMAGE");
            AskForRoll("Roll Damage", State.PlayerDamage);
            yield break;
        }

        resolver.ApplyOutcome(outcome);
        Say("MISS");
        yield return new WaitForSeconds(MessageDelay);
        AfterPlayerAttack();
    }

    IEnumerator DoPlayerDamage()
    {
        CombatNotes.DamageSources.Clear();

        var ability = player.Weapon != null ? player.Weapon.GetAbility(lockedAbility) : null;
        int abilityBonus = ability != null ? ability.GetDamageBonus() : 0;

        int upgradeBonus = 0;
        string upgradeText = "";
        foreach (var u in player.WeaponUpgrades)
        {
            if (u == null) continue;
            int v = u.GetDamageBonus(ability);
            if (v == 0) continue;
            upgradeBonus += v;
            string uName = string.IsNullOrEmpty(u.displayName) ? u.name : u.displayName;
            upgradeText += " +" + v + " (" + uName.ToUpper() + ")";
        }

        player.AbilityDamageBonus = abilityBonus + upgradeBonus;
        var dmg = resolver.RollDamage(pendingOutcome);
        player.AbilityDamageBonus = 0;
        RaiseDice(dmg); yield return DiceWait(); ShowDice("DAMAGE", dmg);

        int riseBonus = ability != null ? ability.GetBonusAfterRoll(dmg, player) : 0;
        if (riseBonus != 0) dmg.FlatAfterMultiplier += riseBonus;

        // Natural roll + each bonus (source)
        string rollText = dmg.Natural.ToString();
        int listed = 0;
        if (abilityBonus != 0)
        {
            string abilityName = ability != null && !string.IsNullOrEmpty(ability.displayName) ? ability.displayName : "WEAPON";
            rollText += " +" + abilityBonus + " (" + abilityName.ToUpper() + ")";
            listed += abilityBonus;
        }

        rollText += upgradeText;
        listed += upgradeBonus;

        foreach (var s in CombatNotes.DamageSources)
        {
            rollText += " " + (s.Value >= 0 ? "+" : "") + s.Value + " (" + s.Key + ")";
            listed += s.Value;
        }
        int other = dmg.Bonus - listed;                  // bonuses with no named source yet
        if (other != 0) rollText += " " + (other > 0 ? "+" : "") + other;
        if (dmg.Multiplier != 1f) rollText += " x" + dmg.Multiplier;
        if (riseBonus != 0) rollText += " +" + riseBonus + " (RISE)";
        int otherFlat = dmg.FlatAfterMultiplier - riseBonus;
        if (otherFlat != 0)
            rollText += " " + (otherFlat > 0 ? "+" : "") + otherFlat + " (" + (dmg.FlatAfterLabel ?? "PENALTY") + ")";

        resolver.ApplyOutcome(pendingOutcome);
        string abilityTag = ability != null ? ability.OnHit(pendingOutcome, player, enemy) : null;
        RefreshBars();
        RefreshRiseLog();   // after OnHit, so a new Rise stack shows immediately

        string tag = CombatNotes.FinesseTriggered ? " (FINESSE)" : "";
        CombatNotes.FinesseTriggered = false;
        Say(rollText + " = " + dmg.Total + " DAMAGE" + tag + (abilityTag != null ? " (" + abilityTag + ")" : ""));
        if (pendingOutcome.DamageDealt > 0 && enemyImage != null) yield return StartCoroutine(Shake());
        yield return WaitForClick();   // the damage line stays until you click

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
        loopEndPending = true;
        // Bleed tick: start of the enemy's turn, before it does anything
        int tick = BleedStatus.StartOfTurn();
        if (tick > 0)
        {
            enemy.TakeDamage(tick);
            RefreshBars();
            yield return SayThen("BLEED " + tick);
            if (CheckFightOver()) yield break;
        }

        int burn = BurnStatus.StartOfTurn();
        if (burn > 0)
        {
            enemy.TakeDamage(burn);
            RefreshBars();
            yield return SayThen("BURN " + burn);
            if (CheckFightOver()) yield break;
        }

        if (EnemySkipsTurn())
        {
            BleedStatus.OnEnemySkipped();   // a paralyzed turn still uses up a bleed turn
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
        if (!player.UsesFixedDefense && !autoResult && !player.BraceActive)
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
        if (skipCooldown > 0) skipCooldown--;   // each enemy attack counts as one defense turn

        bool braced = player.BraceActive;   // guaranteed block: no defense roll, even against a crit
        player.BraceActive = false;         // used up by this attack

        bool autoResult = pendingEnemyAttack.IsCrit || pendingEnemyAttack.IsCritFail;
        var def = (autoResult || braced) ? null : resolver.RollDefense(player, enemy);
        if (def != null)
        {
            RaiseDice(def); yield return DiceWait();
            ShowDice("DEFENSE", def);
            player.NextDefenseBonus = 0;   // Bulwark is used by the defense roll
        }
        var outcome = resolver.ResolveHit(enemy, player, pendingEnemyAttack, def);
        if (braced) { outcome.Hit = false; outcome.Crit = false; }

        int bleedDamage = BleedStatus.OnEnemyAttack(!outcome.Hit);

        if (!autoResult && !braced)
        {
            string defText = def != null ? Describe(def) : player.FixedDefense.ToString();
            string par = CombatNotes.ParalyzeSelf ? " (PARALYZED)" : "";
            CombatNotes.ParalyzeSelf = false;
            Say(defText + " DEFENSE ROLL" + par);
            yield return new WaitForSeconds(RevealDelay);
        }

        bool held = false;

        if (outcome.Hit)
        {
            yield return SayThen(outcome.Crit ? "CRITICAL HIT" : "HIT");
            resolver.RollDamage(outcome);

            if (PlayerCanMitigate())
            {
                incomingOutcome = outcome;
                yield return SayHold(outcome.DamageRoll.Total + " DAMAGE");   // stays until click
                Say("ROLL MITIGATION");                                       // goes away on roll, as before
                AskForRoll("Roll Mitigation", State.PlayerMitigation);
                yield break;
            }

            yield return FinishEnemyHit(outcome);
            held = true;
        }
        else
        {
            resolver.ApplyOutcome(outcome);   // augments still react, so Vanish and Paralyze effects expire
            Say(braced ? "BLOCKED (BRACE)" : "MISS");
            if (CombatNotes.Pending != null)
            {
                yield return SayThen(message.text);
                Say(CombatNotes.Pending);
                CombatNotes.Pending = null;
                RefreshBars();
            }

            if (bleedDamage > 0)
            {
                yield return new WaitForSeconds(MessageDelay);
                enemy.TakeDamage(bleedDamage);
                RefreshBars();
                Say("BLEED " + bleedDamage);
            }
        }
        if (!held) yield return new WaitForSeconds(MessageDelay);

        if (CheckFightOver()) yield break;
        PlayerTurn();
    }

    IEnumerator DoPlayerMitigation()
    {
        var outcome = incomingOutcome;
        var roll = resolver.RollMitigation(outcome);   // heals happen here, before damage lands
        RaiseDice(roll);
        yield return DiceWait();
        RefreshBars();

        string note = "";
        if (CombatNotes.Pending != null) { note = CombatNotes.Pending; CombatNotes.Pending = null; }

        yield return SayThen(roll.Natural + " MITIGATION");
        int reduced = Mathf.Max(0, outcome.DamageRoll.Total - outcome.Mitigation);
        yield return SayHold(reduced + " DAMAGE");
        if (note != "") yield return SayThen(note);

        resolver.ApplyOutcome(outcome);     // applies the reduced damage
        RefreshBars();
        incomingOutcome = null;

        if (CheckFightOver()) yield break;
        PlayerTurn();
    }

    IEnumerator FinishEnemyHit(AttackOutcome outcome)
    {
        resolver.ApplyOutcome(outcome);
        RefreshBars();
        yield return SayHold("YOU TAKE " + outcome.DamageDealt + " DAMAGE");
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
        ConsumableInventory.ResetFight(player);
        RiseStatus.Reset();
        BleedStatus.Reset();
        BurnStatus.Reset();
        FogStatus.Reset();
        bool won = enemy.IsDead && !player.IsDead;

        player.EndFight(won);
        enemy.EndFight(!won);

        if (won)
        {
            int gold = enemy.Data != null ? enemy.Data.goldReward : 0;
            RunState.AddGold(gold);
            RunState.RecordWin();
            Say("VICTORY\n+" + gold + " GOLD");
        }
        else
        {
            Say("YOU DIED");
        }

        FightLog.End(won);

        CombatEvents.RaiseFightEnded(player, won);
        if (won) onVictory.Invoke(); else onDefeat.Invoke();
        return true;
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    static bool HasDigit(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        foreach (char ch in s) if (char.IsDigit(ch)) return true;
        return false;
    }

    // Fog: hide both health bars while FogStatus.Active
    void ApplyFogVisibility()
    {
        bool show = !FogStatus.Active;
        if (enemyBar != null && enemyBar.gameObject.activeSelf != show) enemyBar.gameObject.SetActive(show);
        if (playerBar != null && playerBar.gameObject.activeSelf != show) playerBar.gameObject.SetActive(show);
    }

    void Say(string text)
    {
        FightLog.Message(text);
        if (message != null) message.text = (FogStatus.Active && HasDigit(text)) ? "???" : text;
        ApplyFogVisibility();
    }

    IEnumerator SayThen(string text)
    {
        Say(text);
        yield return new WaitForSeconds(MessageDelay);
    }

    // Shows the message and keeps it until the player clicks anywhere.
    IEnumerator SayHold(string text)
    {
        Say(text);
        yield return WaitForClick();
    }

    IEnumerator WaitForClick()
    {
        yield return null;   // skip the frame of the click that triggered this
        while (true)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) yield break;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) yield break;
            yield return null;
        }
    }

    // Dice animation: tell the dice which number was rolled, then wait for it to finish
    void RaiseDice(RollContext r) { if (r != null && DiceRolled != null) DiceRolled(r.Natural); }

    IEnumerator DiceWait() { while (DiceAnimation.Playing) yield return null; }

    void RefreshRiseLog()
    {
        if (riseLog == null) return;
        if (player == null) return;

        // Only show it while the player's weapon uses Rise, or while stacks exist
        bool usesRise = RiseStatus.Stacks > 0
            || (player.Weapon != null
                && ((player.Weapon.primary != null && player.Weapon.primary is Rise)
                 || (player.Weapon.secondary != null && player.Weapon.secondary is Rise)));

        if (!usesRise)
        {
            riseLog.text = "";
            return;
        }

        riseLog.text = "RISE: " + RiseStatus.Stacks;
    }

    void RefreshCritLog()
    {
        if (critLog == null || player == null) return;

        int threshold = 20;
        string notes = "";
        foreach (var a in player.Inventory.All())
        {
            threshold += a.GetCritShift(player);
            string n = a.GetCritNote(player);
            if (n != null) notes += "\n" + n;
        }
        threshold += ConsumableInventory.CritShift;
        threshold = Mathf.Max(2, threshold);

        critLog.text = "CRIT: " + threshold + (threshold < 20 ? "+" : "") + notes;
    }

    void ShowDice(string label, RollContext r)
    {
        if (diceLog == null || r == null) return;
        if (FogStatus.Active) { diceLog.text = "???"; return; }

        if (r.DieA == 0) { diceLog.text = label + ": " + r.Natural; return; }

        diceLog.text = label + (r.Advantage > 0 ? " ADV" : " DISADV") + ": "
                     + r.DieA + " | " + r.DieB + "\nKEPT " + r.Natural;
    }

    void RefreshBars()
    {
        if (enemyBar != null) { enemyBar.maxValue = enemy.MaxHP; enemyBar.value = enemy.CurrentHP; }
        if (playerBar != null) { playerBar.maxValue = player.MaxHP; playerBar.value = player.CurrentHP; }
        RefreshCritLog();
        RefreshRiseLog();
        ApplyFogVisibility();
    }

    /// <summary>"14 +5 (BLESSED) +2 (FINESSE) +5 (VANISH)": natural roll, then each bonus with its source.</summary>
    string DescribeAttack(RollContext r)
    {
        string s = r.Natural.ToString();
        int listed = 0;

        // Flat bonuses from the player's data and augments
        int baseBonus = player.Data != null ? player.Data.GetBaseBonus(BonusType.Attack) : 0;
        if (baseBonus != 0) { s += Part(baseBonus, "BASE"); listed += baseBonus; }

        foreach (var a in player.Inventory.All())
        {
            int v = a.GetBonus(BonusType.Attack, player);
            if (v == 0) continue;
            string name = string.IsNullOrEmpty(a.displayName) ? a.name : a.displayName;
            s += Part(v, name.ToUpper());
            listed += v;
        }

        // Bonuses added during the roll (Vanish, Risktaker, Critter, Withstand)
        foreach (var src in CombatNotes.AttackSources)
        {
            s += Part(src.Value, src.Key);
            listed += src.Value;
        }

        int other = r.Bonus - listed;                     // anything without a named source
        if (other != 0) s += " " + (other > 0 ? "+" : "") + other;

        if (r.Advantage > 0) s += " ADV";
        else if (r.Advantage < 0) s += " DISADV";
        if (r.RerollCount > 0) s += " REROLL";
        return s;
    }

    string Part(int value, string source)
    {
        return " " + (value >= 0 ? "+" : "") + value + " (" + source + ")";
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