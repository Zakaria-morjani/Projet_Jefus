using UnityEngine;
using UnityEngine.UI;
using TMPro;

// CombatEndScreen gère l'affichage de l'écran de fin de combat.
//
// Responsabilités :
//   1. Afficher "Victoire !" ou "Défaite" selon le résultat
//   2. Mettre le jeu en pause (Time.timeScale = 0)
//   3. Afficher le bouton "Rejouer" uniquement sur défaite
//   4. Reprendre le jeu quand on rejoue ou qu'on quitte
public class CombatEndScreen : MonoBehaviour
{
    [Header("Éléments UI")]
    [Tooltip("Le panneau de fond sombre (Image semi-transparente)")]
    [SerializeField] private GameObject panel;

    [Tooltip("Le texte 'Victoire !' ou 'Défaite'")]
    [SerializeField] private TextMeshProUGUI resultText;

    [Tooltip("Bouton 'Rejouer' — visible seulement sur défaite")]
    [SerializeField] private Button replayButton;

    // Référence au manager pour déclencher le rejouer
    private GridCombatManager combatManager;

    private void Awake()
    {
        // Récupérer le GridCombatManager automatiquement depuis la scène
        combatManager = FindFirstObjectByType<GridCombatManager>();

        // Panneau caché au démarrage
        if (panel != null)
            panel.SetActive(false);

        // Brancher le bouton Rejouer sur sa méthode
        if (replayButton != null)
            replayButton.onClick.AddListener(OnReplayClicked);
    }

    // ─────────────────────────────────────────────────────────────
    // AFFICHAGE DES RÉSULTATS
    // ─────────────────────────────────────────────────────────────

    // Appelé par GridCombatManager.TriggerVictory()
    public void ShowVictory()
    {
        panel.SetActive(true);
        resultText.text = "Victoire !";

        // Pas de bouton Rejouer sur une victoire
        if (replayButton != null)
            replayButton.gameObject.SetActive(false);

        // Pause — Time.timeScale = 0 fige toutes les animations et physiques
        Time.timeScale = 0f;
    }

    // Appelé par GridCombatManager.TriggerDefeat()
    public void ShowDefeat()
    {
        panel.SetActive(true);
        resultText.text = "Défaite";

        // Afficher le bouton Rejouer uniquement sur défaite
        if (replayButton != null)
            replayButton.gameObject.SetActive(true);

        Time.timeScale = 0f;
    }

    // ─────────────────────────────────────────────────────────────
    // ACTIONS DU JOUEUR
    // ─────────────────────────────────────────────────────────────

    // Clic sur "Rejouer" → reprendre le temps et relancer le combat
    private void OnReplayClicked()
    {
        // Reprendre le temps avant tout (sinon rien ne s'exécute)
        Time.timeScale = 1f;

        panel.SetActive(false);

        // Demander au GridCombatManager de relancer le combat
        if (combatManager != null)
            combatManager.RestartCombat();
    }

    // Cacher l'écran (appelé par ExitCombat ou en début de partie)
    public void Hide()
    {
        if (panel != null)
            panel.SetActive(false);

        // Toujours s'assurer que le jeu reprend quand on cache l'écran
        Time.timeScale = 1f;
    }
}
