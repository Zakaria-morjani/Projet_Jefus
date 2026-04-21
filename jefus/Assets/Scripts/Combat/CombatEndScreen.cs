using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CombatEndScreen : MonoBehaviour
{
    [Header("Éléments UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI resultText;

    [Tooltip("Le bouton unique utilisé pour Rejouer ou Continuer")]
    [SerializeField] private Button actionButton;
    [Tooltip("Le composant Text (TMP) enfant du bouton")]
    [SerializeField] private TextMeshProUGUI actionButtonText;

    private GridCombatManager combatManager;
    private bool isVictoryState;

    private void Awake()
    {
        combatManager = FindFirstObjectByType<GridCombatManager>();

        if (panel != null)
            panel.SetActive(false);

        if (actionButton != null)
            actionButton.onClick.AddListener(OnActionButtonClicked);
    }

    public void ShowVictory()
    {
        panel.SetActive(true);
        resultText.text = "Victoire !";

        actionButton.gameObject.SetActive(true);
        actionButtonText.text = "Continuer";
        isVictoryState = true;

        Time.timeScale = 0f;
    }

    public void ShowDefeat()
    {
        panel.SetActive(true);
        resultText.text = "Défaite";

        actionButton.gameObject.SetActive(true);
        actionButtonText.text = "Rejouer";
        isVictoryState = false;

        Time.timeScale = 0f;
    }

    private void OnActionButtonClicked()
    {
        Time.timeScale = 1f;
        panel.SetActive(false);

        if (combatManager == null) return;

        if (isVictoryState)
        {
            combatManager.ExitCombat();
        }
        else
        {
            combatManager.RestartCombat();
        }
    }

    public void Hide()
    {
        if (panel != null)
            panel.SetActive(false);
        Time.timeScale = 1f;
    }
}