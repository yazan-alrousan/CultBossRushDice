using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Writes a readable recap of each fight to a text file.
public static class FightLog
{
    public static bool Enabled = true;
    public static string FilePath;

    static StreamWriter writer;
    static Combatant player, enemy;
    static int turn, damageDealt, damageTaken;
    static bool loadoutWritten, inInitiative;
    static readonly List<string> effects = new List<string>();

    // Called by CombatResolver.Roll for every augment, so the log can name what changed a roll
    public static void NoteEffect(Augment a, int bonusDelta, int advDelta, int rerolls)
    {
        if (writer == null) return;
        if (bonusDelta != 0) effects.Add(Name(a) + " " + Sign(bonusDelta) + " (during roll)");
        if (advDelta > 0) effects.Add(Name(a) + " granted advantage");
        else if (advDelta < 0) effects.Add(Name(a) + " imposed disadvantage");
        if (rerolls > 0) effects.Add(Name(a) + " rerolled x" + rerolls);
    }

    // ---------------------------------------------------------------- lifecycle
    public static void Begin(Combatant p, Combatant e)
    {
        Close();
        if (!Enabled) return;

        player = p; enemy = e;
        turn = 0; damageDealt = 0; damageTaken = 0;
        loadoutWritten = false; inInitiative = false;

        try
        {
            string folder = Application.isEditor
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "FightLogs"))
                : Path.Combine(Application.persistentDataPath, "FightLogs");
            Directory.CreateDirectory(folder);

            FilePath = Path.Combine(folder, "fight_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".txt");
            var stream = new FileStream(FilePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
        }
        catch (Exception ex)
        {
            Debug.LogWarning("FightLog: could not create log file. " + ex.Message);
            writer = null;
            return;
        }

        p.HPChanged += OnHP;
        e.HPChanged += OnHP;

        Line("FIGHT LOG  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Line(p.Name + " vs " + e.Name);
        Line("");
    }

    public static void End(bool won)
    {
        if (writer == null) return;
        Line("");
        Line("==== FIGHT OVER: " + (won ? "VICTORY" : "DEFEAT") + " ====");
        Line("  Turns: " + turn);
        Line("  Damage dealt by you: " + damageDealt + "   Damage you took: " + damageTaken);
        Line("  Final HP: " + player.Name + " " + player.CurrentHP + "/" + player.MaxHP
             + ", " + enemy.Name + " " + enemy.CurrentHP + "/" + enemy.MaxHP);
        Close();
        Debug.Log("Fight log saved: " + FilePath);
    }

    static void Close()
    {
        if (player != null) player.HPChanged -= OnHP;
        if (enemy != null) enemy.HPChanged -= OnHP;
        if (writer != null) { writer.Dispose(); writer = null; }
    }

    // ---------------------------------------------------------------- turns
    public static void Turn(bool playerSide)
    {
        if (writer == null) return;
        EnsureLoadout();
        inInitiative = false;
        turn++;

        Line("");
        Line("==== TURN " + turn + ": " + (playerSide ? "YOUR ATTACK" : enemy.Name.ToUpper() + " ATTACKS") + " ====");
        Line("  HP: " + player.Name + " " + player.CurrentHP + "/" + player.MaxHP
             + ", " + enemy.Name + " " + enemy.CurrentHP + "/" + enemy.MaxHP);
        WriteCounters(player);
        WriteCounters(enemy);
    }

    // Raw per-fight augment memory (Risktaker, Withstand, Vanish, Cripple...). Non-zero only.
    static void WriteCounters(Combatant c)
    {
        var items = new List<string>();
        foreach (var a in c.Inventory.All())
        {
            int v = c.GetCounter(a);
            if (v != 0) items.Add(Name(a) + "=" + v);
        }
        if (items.Count > 0) Line("  augment state (" + Who(c) + "): " + string.Join(", ", items.ToArray()));
    }

    // ---------------------------------------------------------------- rolls
    public static void Roll(RollContext c)
    {
        effects.Clear();
        if (writer == null || c == null) return;
        EnsureLoadout();

        if (c.Type == RollType.Initiative)
        {
            if (!inInitiative) { Line(""); Line("---- INITIATIVE ----"); inInitiative = true; }
        }

        // Break the bonus into its sources
        var parts = new List<string>();
        int known = 0;
        BonusType bt;
        if (TryMap(c.Type, out bt))
        {
            var r = c.Roller;
            int baseBonus = r.Data != null ? r.Data.GetBaseBonus(bt) : 0;
            if (baseBonus != 0) { parts.Add("base " + Sign(baseBonus)); known += baseBonus; }

            if (bt == BonusType.Damage && r.Weapon != null && r.Weapon.damageBonus != 0)
            {
                parts.Add(r.Weapon.displayName + " " + Sign(r.Weapon.damageBonus));
                known += r.Weapon.damageBonus;
            }

            foreach (var a in r.Inventory.All())
            {
                int v = a.GetBonus(bt, r);
                if (v != 0) { parts.Add(Name(a) + " " + Sign(v)); known += v; }
            }
        }

        // Anything left over was added or removed by an augment DURING the roll
        // (Risktaker, Withstand, Vanish, Cripple...)
        foreach (var e in effects)
            if (e.EndsWith("(during roll)")) parts.Add(e.Replace(" (during roll)", ""));

        string line = "  " + c.Type.ToString().ToUpper() + "  " + Who(c.Roller) + " rolled d20 = " + c.Natural;
        if (c.Bonus != 0)
            line += "  | bonus " + Sign(c.Bonus) + (parts.Count > 0 ? " (" + string.Join(", ", parts.ToArray()) + ")" : "");
        if (c.Advantage > 0) line += "  | ADVANTAGE (2 dice, kept highest)";
        else if (c.Advantage < 0) line += "  | DISADVANTAGE (2 dice, kept lowest)";
        if (c.RerollCount > 0) line += "  | REROLLED x" + c.RerollCount;
        if (c.Type == RollType.Damage && c.Multiplier != 1f) line += "  | multiplier x" + c.Multiplier;
        line += "  => TOTAL " + c.Total;
        if (c.IsCrit) line += "  (NATURAL 20)";
        if (c.IsCritFail) line += "  (NATURAL 1)";
        foreach (var e in effects)
            if (!e.EndsWith("(during roll)")) line += "  | " + e;
        effects.Clear();
        Line(line);
    }

    // Called once an attack is fully resolved (damage applied)
    public static void Outcome(AttackOutcome o)
    {
        if (writer == null || o == null) return;
        EnsureLoadout();

        bool natCrit = o.AttackRoll != null && o.AttackRoll.IsCrit;
        bool natFail = o.AttackRoll != null && o.AttackRoll.IsCritFail;
        int atkTotal = o.AttackRoll != null ? o.AttackRoll.Total : 0;

        string defText; int defNum = 0;
        if (natCrit || natFail) defText = "defense roll skipped";
        else if (o.DefenseRoll != null) { defNum = o.DefenseRoll.Total; defText = "defense roll " + defNum; }
        else { defNum = o.DefenseValue; defText = "fixed defense " + defNum; }

        string result;
        if (o.Hit) result = natCrit ? "CRITICAL HIT" : "HIT";
        else if (natFail) result = "CRITICAL FAIL (auto-miss)";
        else if (natCrit || atkTotal > defNum) result = "MISS (forced, e.g. Vanish)";
        else result = "BLOCKED (attack must be HIGHER than defense)";

        Line("  RESULT  " + Who(o.Attacker) + " attack " + atkTotal + " vs " + defText + "  =>  " + result);

        if (o.DamageRoll != null)
        {
            Line("  DAMAGE  roll " + o.DamageRoll.Total
                 + (o.Mitigation > 0 ? ", mitigated -" + o.Mitigation : "")
                 + ", dealt " + o.DamageDealt + " to " + Who(o.Defender));
            if (o.Attacker != null && o.Attacker.IsPlayer) damageDealt += o.DamageDealt;
            else damageTaken += o.DamageDealt;
        }
    }

    // Everything the player sees on screen
    public static void Message(string text)
    {
        if (writer == null || !loadoutWritten || string.IsNullOrEmpty(text)) return;
        Line("  screen: " + text.Replace("\n", " / "));
    }

    static void OnHP(Combatant who, int change)
    {
        Line("  HP  " + Who(who) + " " + Sign(change) + "  ->  " + who.CurrentHP + "/" + who.MaxHP);
    }

    // ---------------------------------------------------------------- setup block
    // Written on the first roll, not in Begin, so augments given after BattleManager.Start show up.
    static void EnsureLoadout()
    {
        if (loadoutWritten) return;
        loadoutWritten = true;
        Line("STARTING SETUP");
        DescribeFighter("  Player", player);
        DescribeFighter("  Enemy ", enemy);
    }

    static void DescribeFighter(string label, Combatant c)
    {
        Line(label + ": " + c.Name + "  HP " + c.CurrentHP + "/" + c.MaxHP
             + (c.UsesFixedDefense ? "  fixed defense " + c.FixedDefense : "  rolls defense"));

        var bonuses = new List<string>();
        AddBonus(bonuses, "initiative", c.GetBonus(BonusType.Initiative));
        AddBonus(bonuses, "attack", c.GetBonus(BonusType.Attack));
        AddBonus(bonuses, "defense", c.GetBonus(BonusType.Defense));
        AddBonus(bonuses, "damage", c.GetBonus(BonusType.Damage));
        Line("    bonuses: " + (bonuses.Count > 0 ? string.Join(", ", bonuses.ToArray()) : "none"));

        if (c.Weapon != null) Line("    weapon: " + c.Weapon.displayName);

        bool any = false;
        foreach (var a in c.Inventory.All())
        {
            if (!any) { Line("    augments:"); any = true; }
            Line("      - " + Name(a) + (string.IsNullOrEmpty(a.description) ? "" : ": " + a.description));
        }
        if (!any) Line("    augments: none");
    }

    // ---------------------------------------------------------------- helpers
    static void AddBonus(List<string> list, string label, int v) { if (v != 0) list.Add(label + " " + Sign(v)); }
    static string Who(Combatant c) { return c == null ? "?" : (c.IsPlayer ? "YOU" : c.Name.ToUpper()); }
    static string Name(Augment a) { return string.IsNullOrEmpty(a.displayName) ? a.name : a.displayName; }
    static string Sign(int n) { return n >= 0 ? "+" + n : n.ToString(); }
    static void Line(string s) { if (writer != null) writer.WriteLine(s); }

    static bool TryMap(RollType t, out BonusType b)
    {
        switch (t)
        {
            case RollType.Initiative: b = BonusType.Initiative; return true;
            case RollType.Attack:     b = BonusType.Attack;     return true;
            case RollType.Defense:    b = BonusType.Defense;    return true;
            case RollType.Damage:     b = BonusType.Damage;     return true;
            default:                  b = BonusType.Attack;     return false;   // Mitigation has no bonuses
        }
    }
}