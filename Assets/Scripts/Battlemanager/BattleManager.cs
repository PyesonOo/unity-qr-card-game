using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    public enum BattleState { Running, Won, Lost }
    public BattleState State { get; private set; } = BattleState.Running;
    public bool IsBattleOver => State != BattleState.Running;

    public bool playerTurn = true;
    public UnityEngine.UI.Button endTurnButton;
    public TMPro.TMP_Text turnStatusText;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (Player.Instance != null)
        {
            Player.Instance.ResetCombatEffects();
        }
        else
        {
            Debug.LogWarning("Kampfeffekte konnten nicht zurückgesetzt werden: Player.Instance ist null.");
        }

        UpdateTurnStatusText();
    }

    public void UpdateTurnStatusText()
    {
        if (endTurnButton != null)
            endTurnButton.interactable = IsPlayerTurn();

        if (turnStatusText == null)
            return;

        // A finished battle always takes priority over the turn flag.
        if (State == BattleState.Won)
        {
            turnStatusText.text = "Kampf gewonnen!";
            turnStatusText.color = new Color32(0xEA, 0xC6, 0x5C, 0xFF);
        }
        else if (State == BattleState.Lost)
        {
            turnStatusText.text = "Kampf verloren!";
            turnStatusText.color = new Color32(0xEF, 0x77, 0x77, 0xFF);
        }
        else if (playerTurn)
        {
            turnStatusText.text = "Du bist am Zug";
            turnStatusText.color = new Color32(0x81, 0xD4, 0x9E, 0xFF);
        }
        else
        {
            turnStatusText.text = "Gegner ist am Zug";
            turnStatusText.color = new Color32(0xF1, 0xAD, 0x68, 0xFF);
        }
    }

    public bool IsPlayerTurn()
    {
        return !IsBattleOver && playerTurn;
    }

    public void EndBattle(BattleState result)
    {
        if (IsBattleOver || result == BattleState.Running)
            return;

        State = result;
        playerTurn = false;
        if (endTurnButton != null)
            endTurnButton.interactable = false;

        UpdateTurnStatusText();
        Debug.Log(result == BattleState.Won ? "Sieg!" : "Niederlage!");
    }

    //Spielzug endet
    public void EndPlayerTurn()
    {
        if (IsBattleOver || !playerTurn)
        {
            return;
        }

        Debug.Log("Spielerzug beendet.");

        playerTurn = false;

        if (endTurnButton != null)
{
    endTurnButton.interactable = false;
}

        UpdateTurnStatusText();
        if (Enemy.Instance != null && !Enemy.Instance.isDead)
        {
            Enemy.Instance.StartCoroutine(
                Enemy.Instance.AttackPlayer()
            );
        }
    }

    
    //Spielzug endet mit gespeicherten Mana
public void StartPlayerTurn()
{
    if (IsBattleOver || playerTurn)
        return;

    playerTurn = true; //Spieler ist am Zug

    if (endTurnButton != null)
{
    endTurnButton.interactable = true;
}

    UpdateTurnStatusText();
    if (Player.Instance != null)
    {
        Player.Instance.currentMana += Player.Instance.maxMana + Player.Instance.bonusManaPerTurn;
        Player.Instance.UpdateManaText(); // Wenn der Spielzug wieder anfängt, wird das gespeicherte Mana addiert

        Debug.Log(
            "Spielerzug beginnt. Mana: " +
            Player.Instance.currentMana
        );
    }
}
}
