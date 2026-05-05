using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class StatsMenuUI : MonoBehaviour
{
    [Header("Panel à afficher/cacher")]
    [SerializeField] private GameObject statsPanel;

    [Header("Section XP / Niveau")]
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Image           xpBarFill;
    [SerializeField] private TextMeshProUGUI xpValueText;

    [Header("Textes des lignes de stats")]
    [SerializeField] private TextMeshProUGUI killsText;
    [SerializeField] private TextMeshProUGUI deathsText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI damageDealtText;
    [SerializeField] private TextMeshProUGUI damageTakenText;
    [SerializeField] private TextMeshProUGUI kdRatioText;

    private bool isOpen = false;

    void Start()
    {
        statsPanel.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            if (!GridCombatManager.IsInCombat)
            {
                if (isOpen) Close();
                else Open();
            }
        }

        if (isOpen)
            RefreshTime();
    }

    void Open()
    {
        isOpen = true;
        statsPanel.SetActive(true);
        RefreshAll();
    }

    void Close()
    {
        isOpen = false;
        statsPanel.SetActive(false);
    }

    void RefreshAll()
    {
        if (PlayerStatsManager.Instance == null) return;
        var s = PlayerStatsManager.Instance;

        if (levelText  != null) levelText.text  = $"NIVEAU {s.Level}";
        if (xpValueText != null) xpValueText.text = $"{s.CurrentXP} / {s.XPForNextLevel} XP";
        if (xpBarFill  != null) xpBarFill.fillAmount = s.XPForNextLevel > 0
            ? (float)s.CurrentXP / s.XPForNextLevel : 0f;

        if (killsText != null) killsText.text = $"Monstres tués : {s.Kills}";
        if (deathsText != null) deathsText.text = $"Décès : {s.Deaths}";
        if (damageDealtText != null) damageDealtText.text = $"Dégâts infligé : {s.DamageDealt}";
        if (damageTakenText != null) damageTakenText.text = $"Dégâts reçus : {s.DamageTaken}";
        if (kdRatioText != null) kdRatioText.text = $"Ratio K/D : {s.KDRatio:F2}";

        RefreshTime();
    }

    void RefreshTime()
    {
        if (PlayerStatsManager.Instance == null || timeText == null) return;
        timeText.text = $"Temps : {FormatTime(PlayerStatsManager.Instance.TimePlayed)}";
    }

    string FormatTime(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)(seconds % 3600 / 60);
        int s = (int)(seconds % 60);
        return $"{h:00}:{m:00}:{s:00}";
    }
}
