using UnityEngine;
// Required namespace for Unity's new Input System
using UnityEngine.InputSystem;

public class UpgradeStation : MonoBehaviour
{
    public enum UpgradeType { Damage, VampiricLeech }

    [Header("Shop Configuration")]
    public UpgradeType upgradeType;
    public int upgradeCost = 50;
    public string upgradeName = "Damage Boost (+1 Damage)";
    [Tooltip("How much attack damage one purchase adds. Only used by the Damage upgrade.")]
    public int damageIncrease = 1;

    [Header("Interaction Settings")]
    public float interactionDistance = 3.0f;

    private Transform playerTransform;
    private bool hasNotifiedPlayer = false;

    void Start()
    {
        FindPlayer();
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);

        if (distance <= interactionDistance)
        {
            if (!hasNotifiedPlayer)
            {
                Debug.Log($"Near {upgradeName}! Press 'E' to buy for {upgradeCost} Gold.");
                hasNotifiedPlayer = true;
            }

            // --- UPDATED FOR NEW INPUT SYSTEM ---
            // Checks if the 'E' key was pressed this frame using the new Input System
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryBuyUpgrade();
            }
            // ------------------------------------
        }
        else
        {
            hasNotifiedPlayer = false;
        }
    }

    void TryBuyUpgrade()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.playerGold >= upgradeCost)
        {
            switch (upgradeType)
            {
                case UpgradeType.Damage:
                    GameManager.Instance.playerGold -= upgradeCost;

                    // Applies to the player's attacks right away
                    PlayerAttack.extraDamagePurchased += damageIncrease;

                    Debug.Log($"SUCCESS: Purchased Damage! Total bonus damage: +{PlayerAttack.extraDamagePurchased}");
                    Destroy(gameObject);
                    break;

                case UpgradeType.VampiricLeech:
                    if (GameManager.Instance.hasVampiricUpgrades)
                    {
                        Debug.Log("You already own Vampiric Leech!");
                        return;
                    }

                    GameManager.Instance.playerGold -= upgradeCost;
                    GameManager.Instance.hasVampiricUpgrades = true;
                    Debug.Log("SUCCESS: Purchased Vampiric Leech! You now heal on hazard kills.");
                    Destroy(gameObject);
                    break;
            }
        }
        else
        {
            Debug.Log($"Not enough gold! You have {GameManager.Instance.playerGold} gold, but need {upgradeCost}.");
        }
    }
}
