using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GadgetUI : MonoBehaviour
{
    public static GadgetUI Instance { get; private set; }

    [System.Serializable]
    public class GadgetSlotUI
    {
        public GameObject slotRoot;
        public Image iconBG;
        public Image cooldownOverlay;
        public TextMeshProUGUI countdownText;
        public TextMeshProUGUI keyLabel;
        public TextMeshProUGUI nameLabel;
        public GameObject lockedOverlay;

        [System.NonSerialized] public float flashTimer = 0f;
        [System.NonSerialized] public Color originalIconColor = Color.white;
    }

    [Header("Gadget Slots (size 3)")]
    public GadgetSlotUI[] slots;

    [Header("Android Gadget Slots (size 3, mirrors PC slots)")]
    public GadgetSlotUI[] androidSlots;

    [Header("Colours")]
    public Color readyColour = new Color(0f, 0.8f, 1f, 1f);
    public Color cooldownColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);
    public Color flashColour = new Color(0f, 1f, 0.4f, 1f);
    public float flashDuration = 0.25f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        CacheOriginalColors(slots);
        CacheOriginalColors(androidSlots);
    }

    private void CacheOriginalColors(GadgetSlotUI[] slotArray)
    {
        if (slotArray == null) return;
        foreach (GadgetSlotUI slot in slotArray)
        {
            if (slot?.iconBG != null)
                slot.originalIconColor = slot.iconBG.color;
        }
    }

    void Update()
    {
        if (GadgetManager.Instance == null) return;
        UpdateSlots(slots);
        UpdateSlots(androidSlots);
    }

    private void UpdateSlots(GadgetSlotUI[] slotArray)
    {
        if (slotArray == null) return;

        for (int i = 0; i < slotArray.Length; i++)
        {
            GadgetSlotUI slot = slotArray[i];
            if (slot == null) continue;

            bool locked = !GadgetManager.Instance.IsUnlocked(i);
            bool onCooldown = GadgetManager.Instance.IsOnCooldown(i);
            float timer = GadgetManager.Instance.GetCooldownTimer(i);
            float maxCD = GadgetManager.Instance.GetMaxCooldown(i);

            if (slot.lockedOverlay != null)
                slot.lockedOverlay.SetActive(locked);

            if (slot.cooldownOverlay != null)
            {
                float fill = onCooldown && maxCD > 0f ? timer / maxCD : 0f;
                slot.cooldownOverlay.fillAmount = fill;
                slot.cooldownOverlay.enabled = fill > 0.01f;
            }

            if (slot.countdownText != null)
            {
                bool showCountdown = onCooldown && timer > 0.1f;
                if (showCountdown)
                    slot.countdownText.text = $"{timer:F1}";
                slot.countdownText.enabled = showCountdown;
            }

            if (slot.iconBG != null)
            {
                if (slot.flashTimer > 0f)
                {
                    slot.iconBG.color = flashColour;
                    slot.flashTimer -= Time.deltaTime;
                }
                else if (locked)
                {
                    slot.iconBG.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
                }
                else if (onCooldown)
                {
                    slot.iconBG.color = new Color(
                        slot.originalIconColor.r * 0.4f,
                        slot.originalIconColor.g * 0.4f,
                        slot.originalIconColor.b * 0.4f,
                        slot.originalIconColor.a);
                }
                else
                {
                    slot.iconBG.color = readyColour;
                }
            }
        }
    }

    public void OnGadgetActivated(int slot, float cooldown)
    {
        if (slots != null && slot >= 0 && slot < slots.Length && slots[slot] != null)
            slots[slot].flashTimer = flashDuration;

        if (androidSlots != null && slot >= 0 && slot < androidSlots.Length && androidSlots[slot] != null)
            androidSlots[slot].flashTimer = flashDuration;
    }

    public void RefreshLockState()
    {
        Debug.Log("[GadgetUI] Lock state refreshed.");
    }
}
