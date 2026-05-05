using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Ce script gère le PNJ sur la map 
//   - Affiche un "?" au-dessus du PNJ quand la quête est disponible
//   - Affiche un bouton "Interagir" quand le héros est proche
//   - Gère les 3 états : disponible / en cours / terminée
public class NPCInteract : MonoBehaviour
{
    [Header("Références scène")]
    [SerializeField] private GameObject heroObject;

    [Header("Visuel PNJ")]
    // Le point d'interrogation au-dessus du PNJ
    [SerializeField] private GameObject questionMark;

    [Header("UI Bouton et dialogue")]
    // Le bouton "Interagir" 
    [SerializeField] private Button interactButton;
    // Le texte du dialogue affiché quand on parle au PNJ
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("Paramètres")]
    [SerializeField] private float interactRadius = 2.5f;

    // Textes affichés selon l'état de la quête
    private const string TexteDisponible = "Aventurier ! Un monstre rôde dans la région.\nVaincs-le et je te récompenserai !";
    private const string TexteEnCours = "Le monstre est encore en vie...\nVa le vaincre et reviens me voir !";
    private const string TexteTerminee = "Bravo ! Tu as réussi.\nVoici ta récompense : +1 PA pour tous tes combats !";

    void Start()
    {
        //  ajouter le bouton "Interagir" dès le démarrage
        if (interactButton != null)
            interactButton.onClick.AddListener(OnInteractClicked);

        // Cacher le bouton et le dialogue au départ
        SetInteractButtonVisible(false);
        SetDialogueVisible(false);
    }

    void Update()
    {
        if (heroObject == null || QuestManager.Instance == null) return;

        float dist = Vector2.Distance(transform.position, heroObject.transform.position);
        bool isNear = dist <= interactRadius;

        // Le bouton "Interagir" n'apparaît que si :le héros est proche ET la quête n'est pas encore terminée (après, plus besoin d'interagir)
        bool showButton = isNear && !QuestManager.Instance.QuestComplete;
        SetInteractButtonVisible(showButton);

        // Si le héros s'éloigne, fermer le dialogue
        if (!isNear)
            SetDialogueVisible(false);

        // Le "?" disparaît une fois la quête terminée
        if (questionMark != null)
            questionMark.SetActive(!QuestManager.Instance.QuestComplete);
    }

    // ─── Appelé quand le joueur clique sur le bouton "Interagir" ───
    void OnInteractClicked()
    {
        if (QuestManager.Instance == null) return;

        // Démarrer la quête si ce n'est pas encore fait
        if (!QuestManager.Instance.QuestStarted)
            QuestManager.Instance.StartQuest();

        // Afficher le bon texte selon l'état
        SetDialogueVisible(true);
        UpdateDialogue();
    }

    void UpdateDialogue()
    {
        if (dialogueText == null) return;

        if (QuestManager.Instance.QuestComplete)
            dialogueText.text = TexteTerminee;
        else if (QuestManager.Instance.QuestStarted)
            dialogueText.text = TexteEnCours;
        else
            dialogueText.text = TexteDisponible;
    }

    void SetInteractButtonVisible(bool visible)
    {
        if (interactButton != null)
            interactButton.gameObject.SetActive(visible);
    }

    void SetDialogueVisible(bool visible)
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(visible);
    }
}