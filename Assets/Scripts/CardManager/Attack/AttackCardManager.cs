using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class AttackCardManager : MonoBehaviour
{
    public static AttackCardManager Instance;

    public string currentAttackCard;
    public int attackValue;

    public List<string> collectedCards = new List<string>();
    private string lastScannedCard = "";

    public TMP_Text attackCardText;
    public bool isDead = false;
    private bool hasPlayedCardInfo;

    private void Awake()
    {
        Instance = this;
        Debug.Log("AttackCardManager gestartet");
    }

    private void Start()
    {
        // Do not overwrite a card already played by another component during Start.
        if (!hasPlayedCardInfo)
            UpdateCardInfo();
    }

    // The existing Inspector references remain on Player and this manager.
    // Call only after a card has passed validation and applied its effect.
    public void UpdateCardInfo(string cardName = null, string cardType = null,
        string details = null, int manaCost = 0)
    {
        bool hasCard = !string.IsNullOrEmpty(cardName);
        if (hasCard)
            hasPlayedCardInfo = true;

        if (Player.Instance != null && Player.Instance.currentCardText != null)
        {
            Player.Instance.currentCardText.text = hasCard
                ? cardName + "\nTyp: " + cardType
                : "Noch keine Karte gespielt";
        }

        if (attackCardText != null)
        {
            attackCardText.text = hasCard
                ? details + "\nMana-Kosten: " + manaCost
                : string.Empty;
        }
    }

    public void ReceiveCard(string cardId)
    {
        if (string.IsNullOrWhiteSpace(cardId))
        {
            Debug.Log("Karte ignoriert: Leere Karten-ID.");
            return;
        }

        if (BattleManager.Instance != null && BattleManager.Instance.IsBattleOver)
            return;

        //verhindert, dass im gegnerischen Zug Karten gespielt werden
        if (BattleManager.Instance != null &&
    !BattleManager.Instance.IsPlayerTurn())
{
    Debug.Log("Karte ignoriert: Gegner ist am Zug.");
    return;
}
        // Doppelte Scans verhindern
        if (cardId == lastScannedCard)
        {
            return;
        }

        if (cardId.StartsWith("PWR_"))
        {
            ReceivePowerCard(cardId);
            return;
        }

        if (cardId.StartsWith("DEF_"))
        {
            if (DefenseCardManager.Instance == null)
            {
                Debug.LogError("Verteidigungskarte ignoriert: DefenseCardManager fehlt.");
                return;
            }

            lastScannedCard = cardId;
            DefenseCardManager.Instance.ReceiveDefenseCard(cardId);
            return;
        }

        // Angriffskarten wie bisher verarbeiten
        if (!cardId.StartsWith("ATK"))
        {
            Debug.Log("Keine Angriffskarte: " + cardId);
            return;
        }

        if (AttackCardDaten.Instance == null || Player.Instance == null)
        {
            Debug.LogError("Angriff ignoriert: Kartendatenbank oder Player fehlt.");
            return;
        }

        if (Enemy.Instance != null && Enemy.Instance.isDead)
{
    Debug.Log("Angriff ignoriert: Enemy ist bereits besiegt.");
    return;
}

        lastScannedCard = cardId;

        currentAttackCard = cardId;
        collectedCards.Add(cardId);

        Debug.Log("Gescannter Text: [" + cardId + "]");

        // Karte aus der Datenbank holen
        AttackCard card = AttackCardDaten.Instance.GetCard(cardId);

        if (card == null)
        {
            Debug.Log("Karte nicht in der Datenbank gefunden.");
            return;
        }

        attackValue = card.attackValue + Player.Instance.bonusAttackDamage;

        Debug.Log("Gefundene Karte: " + card.name +
            ". Basis-Schaden: " + card.attackValue +
            ", Bonus: " + Player.Instance.bonusAttackDamage +
            ", Gesamtschaden: " + attackValue);

        //Wenn wir kein Mana mehr haben
        if (Player.Instance.currentMana < card.manaCost)
{
    Debug.Log("Nicht genug Mana!");
    return;
}
        //Mana abzug
       Player.Instance.currentMana -= card.manaCost;

    Player.Instance.UpdateManaText();
Debug.Log(
    "Mana verbraucht: " + card.manaCost +
    ". Verbleibendes Mana: " + Player.Instance.currentMana
); 

       if (Enemy.Instance != null)
{
    int lifeBeforeAttack = Enemy.Instance.currentLife;
    Enemy.Instance.TakeDamage(attackValue);
    // Report actual life lost, including boosts and limited by remaining life.
    int damageDealt = Mathf.Max(0, lifeBeforeAttack - Enemy.Instance.currentLife);
    UpdateCardInfo(card.name, "Angriff", "Schaden: " + damageDealt, card.manaCost);
}
else
{
    Debug.LogError("Enemy.Instance ist NULL!");
}

        Debug.Log("Angriffskarte gespeichert: " + cardId);

        // Erst Schaden und Kampfende auswerten, dann den Gegnerzug starten.
        if (Player.Instance.currentMana == 0 &&
            BattleManager.Instance != null && !BattleManager.Instance.IsBattleOver)
        {
            Debug.Log("Mana ist auf 0. Spielerzug wird beendet.");
            BattleManager.Instance.EndPlayerTurn();
        }
    }
    private void ReceivePowerCard(string cardId)
    {
        if (PowerCardDaten.Instance == null || Player.Instance == null)
        {
            Debug.LogError("Power-Karte ignoriert: Kartendatenbank oder Player fehlt.");
            return;
        }

        PowerCard card = PowerCardDaten.Instance.GetCard(cardId);
        if (card == null)
        {
            Debug.Log("Power-Karte nicht in der Datenbank gefunden: " + cardId);
            return;
        }

        if (card.manaCost < 0 ||
            (card.powerType != PowerType.ManaBoost && card.powerType != PowerType.AttackBoost))
        {
            Debug.LogError("Power-Karte hat ungültige Daten: " + cardId);
            return;
        }

        if (Player.Instance.currentMana < card.manaCost)
        {
            Debug.Log("Nicht genug Mana für Power-Karte: " + card.name);
            return;
        }

        lastScannedCard = cardId;
        Player.Instance.currentMana -= card.manaCost;

        switch (card.powerType)
        {
            case PowerType.ManaBoost:
                Player.Instance.bonusManaPerTurn += card.powerValue;
                Debug.Log("Power-Karte aktiviert: " + card.name +
                    ". Gesamtbonus Mana pro Runde: " + Player.Instance.bonusManaPerTurn);
                break;
            case PowerType.AttackBoost:
                Player.Instance.bonusAttackDamage += card.powerValue;
                Debug.Log("Power-Karte aktiviert: " + card.name +
                    ". Gesamtbonus Angriffsschaden: " + Player.Instance.bonusAttackDamage);
                break;
        }

        Player.Instance.UpdateManaText();
        Player.Instance.UpdatePowerTexts();

        string bonusDetails = card.powerType == PowerType.ManaBoost
            ? "Bonus: +" + card.powerValue + " Mana pro Runde"
            : "Bonus: +" + card.powerValue + " Angriffsschaden";
        UpdateCardInfo(card.name, "Power", bonusDetails, card.manaCost);

        if (Player.Instance.currentMana == 0 &&
            BattleManager.Instance != null && !BattleManager.Instance.IsBattleOver)
        {
            Debug.Log("Mana ist auf 0. Spielerzug wird beendet.");
            BattleManager.Instance.EndPlayerTurn();
        }
    }

    public void ResetLastScannedCard()
{
    lastScannedCard = "";
}

    public string GetCurrentCard()
    {
        return currentAttackCard;
    }
}
