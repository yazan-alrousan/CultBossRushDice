using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BattleManager : MonoBehaviour
{
    public Slider enemyBar, playerBar;
    public TMP_Text message;
    public Button rollButton;
    public TMP_Text rollButtonLabel;
    public RectTransform enemyImage;

    public int enemyAC = 12;
    public int playerDamage = 10;
    public int enemyDamage = 5;
    public int enemyMaxHP = 30;
    public int playerMaxHP = 20;

    enum State { Initiative, PlayerAttack, PlayerDodge, Busy, Over }
    State state = State.Busy;

    int enemyHP, playerHP;
    int enemyInitRoll, enemyAttackRoll;

    int D20() { return Random.Range(1, 21); }

    void Start()
    {
        enemyHP = enemyMaxHP; playerHP = playerMaxHP;
        enemyBar.maxValue = enemyMaxHP; enemyBar.value = enemyHP;
        playerBar.maxValue = playerMaxHP; playerBar.value = playerHP;
        BeginInitiative();
    }

    // Shows the roll button with a label and sets what the next press means
    void AskForRoll(string label, State next)
    {
        state = next;
        rollButtonLabel.text = label;
        rollButton.gameObject.SetActive(true);
    }

    void BeginInitiative()
    {
        enemyInitRoll = D20();
        message.text = "ROLL INITIATIVE!";
        AskForRoll("Roll Initiative", State.Initiative);
    }

    // Hooked to RollButton's OnClick
    public void OnRollPressed()
    {
        State pressed = state;
        if (pressed == State.Busy || pressed == State.Over) return;

        state = State.Busy;
        rollButton.gameObject.SetActive(false);

        if (pressed == State.Initiative) StartCoroutine(DoInitiative());
        else if (pressed == State.PlayerAttack) StartCoroutine(DoPlayerAttack());
        else if (pressed == State.PlayerDodge) StartCoroutine(DoPlayerDodge());
    }

    IEnumerator DoInitiative()
    {
        int p = D20();
        message.text = "YOU GOT " + p + ". PIG ROLLED " + enemyInitRoll + ".";
        yield return new WaitForSeconds(3f);

        if (p == enemyInitRoll)
        {
            message.text = "DRAW";
            yield return new WaitForSeconds(3f);
            BeginInitiative();
        }
        else if (p > enemyInitRoll)
        {
            message.text = "YOUR TURN";
            yield return new WaitForSeconds(3f);
            PlayerTurn();
        }
        else
        {
            message.text = "PIG'S TURN";
            yield return new WaitForSeconds(3f);
            EnemyTurn();
        }
    }

    void PlayerTurn()
    {
        message.text = "ROLL HIGHER THAN " + enemyAC + ".";
        AskForRoll("Roll Attack", State.PlayerAttack);
    }

    IEnumerator DoPlayerAttack()
    {
        int r = D20();
        message.text = "YOU GOT " + r + "...";
        yield return new WaitForSeconds(3f);

        if (r > enemyAC)
        {
            enemyHP -= playerDamage;
            enemyBar.value = Mathf.Max(enemyHP, 0);
            message.text = "Hit! You deal " + playerDamage + " damage.";
            yield return StartCoroutine(Shake());
        }
        else
        {
            message.text = "MISS!";
        }
        yield return new WaitForSeconds(3f);

        if (enemyHP <= 0)
        {
            message.text = "VICTORY!";
            state = State.Over;
            yield break;
        }
        EnemyTurn();
    }

    void EnemyTurn()
    {
        enemyAttackRoll = D20();
        message.text = "PIG ROLLED " + enemyAttackRoll + ". ROLL HIGHER TO DODGE!";
        AskForRoll("Roll Dodge", State.PlayerDodge);
    }

    IEnumerator DoPlayerDodge()
    {
        int r = D20();
        message.text = "YOU GOT " + r + "...";
        yield return new WaitForSeconds(3f);

        if (r > enemyAttackRoll)
        {
            message.text = "DODGE!";
        }
        else
        {
            playerHP -= enemyDamage;
            playerBar.value = Mathf.Max(playerHP, 0);
            message.text = "HIT!  " + enemyDamage + " DAMAGE!";
        }
        yield return new WaitForSeconds(3f);

        if (playerHP <= 0)
        {
            message.text = "YOU DIED...";
            state = State.Over;
            yield break;
        }
        PlayerTurn();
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
}