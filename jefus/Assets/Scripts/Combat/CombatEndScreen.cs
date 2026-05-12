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

    private bool isVictoryState;

    private void Awake()
    {
        if (panel != null)
            panel.SetActive(false);

        if (actionButton != null)
            actionButton.onClick.AddListener(OnActionButtonClicked);
    }

    public void ShowVictory()
    {
        panel.SetActive(true);
        resultText.text = "Victoire !";
        isVictoryState = true;
        PrepareButton("Continuer");
        Time.timeScale = 0f;
    }

    public void ShowDefeat()
    {
        panel.SetActive(true);
        resultText.text = "Défaite";
        isVictoryState = false;
        PrepareButton("Rejouer");
        Time.timeScale = 0f;
    }

    private void PrepareButton(string label)
    {
        if (actionButton == null) return;
        actionButton.gameObject.SetActive(true);
        actionButton.interactable = true;
        actionButton.onClick.RemoveListener(OnActionButtonClicked);
        actionButton.onClick.AddListener(OnActionButtonClicked);
        if (actionButtonText != null) actionButtonText.text = label;
    }

    private void OnActionButtonClicked()
    {
        Time.timeScale = 1f;
        panel.SetActive(false);

        // Utilise le singleton au lieu d'une référence cachée (qui pouvait être null)
        if (GridCombatManager.Instance == null) return;

        if (isVictoryState)
            GridCombatManager.Instance.ExitCombatVictory();
        else
            GridCombatManager.Instance.RestartCombat();
    }

    public void Hide()
    {
        if (panel != null)
            panel.SetActive(false);
        Time.timeScale = 1f;
    }
}