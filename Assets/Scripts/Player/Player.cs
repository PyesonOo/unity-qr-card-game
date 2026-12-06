using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    public static Player Instance;

    public int maxLife = 20;
    public int currentLife = 20;

    public int maxMana = 3;
    public int currentMana = 3;

    public int bonusManaPerTurn = 0;
    public int bonusAttackDamage = 0;

    public bool hasActiveShield = false;
    public int shieldWeakBlockPercent = 0;
    public int shieldStrongBlockPercent = 0;

    public Slider lifeBar;
    public TMP_Text playerHealthValueText;

    public TMP_Text currentCardText;

    public TMP_Text manaText;
    public TextMeshProUGUI shieldStatusText;
    public TextMeshProUGUI manaBoostText;
    public TextMeshProUGUI attackBoostText;

 private void Awake()
{
    Instance = this;


}

private void Start()
{
    Debug.Log("1");
    UpdateHealthDisplay();

    Debug.Log("2");

    Debug.Log("3");

    UpdateManaText();
    UpdateShieldText();
    UpdatePowerTexts();

    Debug.Log("4");
}

public void UpdateManaText()
{
    if (manaText == null)
    {
        Debug.LogError("manaText ist NULL!");
        return;
    }

    int regeneration = maxMana + bonusManaPerTurn;
    string regenerationSign = regeneration >= 0 ? "+" : string.Empty;
    // Keep even large values on one line within the existing header text area.
    // These are runtime presentation settings; the scene is left unchanged.
    manaText.enableAutoSizing = true;
    manaText.fontSizeMin = 32f;
    manaText.fontSizeMax = 40f;
    manaText.textWrappingMode = TextWrappingModes.NoWrap;
    manaText.text = "Mana: " + currentMana + " (" + regenerationSign +
        regeneration + " pro Runde)";
}

public void UpdateHealthDisplay()
{
    if (lifeBar != null)
    {
        lifeBar.maxValue = maxLife;
        lifeBar.value = currentLife;
    }

    if (playerHealthValueText != null)
        playerHealthValueText.text = currentLife + " / " + maxLife + " LP";
}
public void UpdateShieldText()
{
    if (shieldStatusText == null)
    {
        Debug.LogWarning("shieldStatusText ist NULL!");
        return;
    }

    if (hasActiveShield)
        shieldStatusText.text = "Energieschild: Aktiv";

    shieldStatusText.gameObject.SetActive(hasActiveShield);
}

public void UpdatePowerTexts()
{
    if (manaBoostText != null)
    {
        manaBoostText.text = "Mana Boost: +" + bonusManaPerTurn + " pro Runde";
        manaBoostText.gameObject.SetActive(bonusManaPerTurn != 0);
    }
    else
    {
        Debug.LogWarning("manaBoostText ist NULL!");
    }

    if (attackBoostText != null)
    {
        attackBoostText.text = "Attack Boost: +" + bonusAttackDamage + " Schaden";
        attackBoostText.gameObject.SetActive(bonusAttackDamage != 0);
    }
    else
    {
        Debug.LogWarning("attackBoostText ist NULL!");
    }
}

public void ResetCombatEffects()
{
    bonusManaPerTurn = 0;
    bonusAttackDamage = 0;
    hasActiveShield = false;
    shieldWeakBlockPercent = 0;
    shieldStrongBlockPercent = 0;

    UpdateManaText();
    UpdatePowerTexts();
    UpdateShieldText();
}

public void TakeEnemyAttack(int damage, bool isStrongAttack)
{
    if (BattleManager.Instance != null && BattleManager.Instance.IsBattleOver)
        return;

    string attackType = isStrongAttack ? "Starker Angriff" : "Schwacher Angriff";

    if (!hasActiveShield)
    {
        Debug.Log(attackType + ". Ursprünglicher Schaden: " + damage +
            ". Blockwert: 0 %. Tatsächlich erhaltener Schaden: " + damage +
            ". Kein aktiver Schild; kein Schild verbraucht.");
        TakeDamage(damage);
        return;
    }

    int blockPercent = Mathf.Clamp(
        isStrongAttack ? shieldStrongBlockPercent : shieldWeakBlockPercent, 0, 100);
    int finalDamage = Mathf.FloorToInt(damage * (100 - blockPercent) / 100f);

    hasActiveShield = false;
    shieldWeakBlockPercent = 0;
    shieldStrongBlockPercent = 0;
    UpdateShieldText();

    Debug.Log(attackType + ". Ursprünglicher Schaden: " + damage +
        ". Blockwert: " + blockPercent +
        " %. Tatsächlich erhaltener Schaden: " + finalDamage +
        ". Schild verbraucht; alle Schildwerte zurückgesetzt.");

    TakeDamage(finalDamage);
}

public void TakeDamage(int damage)
{
    if (BattleManager.Instance != null && BattleManager.Instance.IsBattleOver)
        return;

    currentLife -= damage;

    if (currentLife < 0)
    {
        currentLife = 0;
    }

    UpdateHealthDisplay();

    if (currentLife == 0 && BattleManager.Instance != null)
        BattleManager.Instance.EndBattle(BattleManager.BattleState.Lost);

    Debug.Log(
        "Player bekommt " + damage +
        " Schaden. Leben: " + currentLife
    );
}
}
