using UnityEngine;

// Gère le PNJ sur la map :
//   - "?" au-dessus du PNJ (World Space, déjà configuré dans la scène)
//   - Bouton "Parler" en bas à gauche quand le héros est proche (comme "Lancer le combat")
//   - Panel de dialogue centré avec Accepter / Fermer
public class NPCInteract : MonoBehaviour
{
    [Header("Références scène")]
    [SerializeField] private GameObject heroObject;

    [Header("Visuel PNJ")]
    // Le "?" au-dessus du PNJ — GameObject World Space déjà dans la scène
    [SerializeField] private GameObject questionMark;

    [Header("Paramètres")]
    [SerializeField] private float interactRadius = 2.5f;
    [SerializeField] private string npcName = "Villageois";

    // État interne
    private bool isNear            = false;
    private bool dialogueOpen      = false;
    private bool rewardSoundPlayed = false; // son joué une seule fois quand le joueur voit la récompense

    // Textes selon l'état de la quête
    private const string TexteDisponible = "Aventurier ! Un monstre dangereux rôde dans la région.\nVaincs-le 3 fois pour prouver ta valeur !\nJe te récompenserai d'un bonus permanent !";
    private const string TexteTerminee   = "Bravo ! Tu as vaincu le monstre 3 fois.\nVoici ta récompense : +1 PA pour tous tes combats !";

    void Update()
    {
        if (heroObject == null || QuestManager.Instance == null) return;

        float dist = Vector2.Distance(transform.position, heroObject.transform.position);
        isNear = dist <= interactRadius;

        // Fermer le dialogue si le héros s'éloigne
        if (!isNear) dialogueOpen = false;

        // Le "?" disparaît quand la quête est terminée
        if (questionMark != null)
            questionMark.SetActive(!QuestManager.Instance.QuestComplete);
    }

    void OnGUI()
    {
        if (QuestManager.Instance == null) return;

        // ── Bouton "Parler" en bas à gauche (comme "Lancer le combat") ──────────
        // Toujours visible quand on est proche — le dialogue final permet de voir la récompense
        if (isNear && !dialogueOpen)
        {
            if (GUI.Button(new Rect(10, Screen.height - 60, 150, 40), "Parler"))
                dialogueOpen = true;
        }

        // ── Panel de dialogue centré ──────────────────────────────────────────
        if (dialogueOpen)
        {
            // Jouer le son de récompense UNE SEULE FOIS quand le joueur voit le message final
            if (QuestManager.Instance.QuestComplete && !rewardSoundPlayed)
            {
                rewardSoundPlayed = true;
                SoundManager.Instance?.PlayQuestComplete();
            }
            float pw = 420f;   // largeur du panel
            float ph = 220f;   // hauteur du panel
            float px = (Screen.width  - pw) / 2f;
            float py = (Screen.height - ph) / 2f;

            // Fond du panel
            GUI.Box(new Rect(px, py, pw, ph), npcName);

            // Texte du dialogue — affiche la progression quand la quête est en cours
            string texte;
            if (QuestManager.Instance.QuestComplete)
                texte = TexteTerminee;
            else if (QuestManager.Instance.QuestStarted)
                texte = $"Le monstre est encore dangereux...\nVictoires : {QuestManager.Instance.KillCount} / {QuestManager.Instance.KillsRequired}\nContinue !";
            else
                texte = TexteDisponible;

            GUI.Label(new Rect(px + 20, py + 40, pw - 40, ph - 100), texte);

            // Bouton "Accepter" — visible seulement si la quête n'a pas encore commencé
            if (!QuestManager.Instance.QuestStarted && !QuestManager.Instance.QuestComplete)
            {
                if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête"))
                {
                    QuestManager.Instance.StartQuest();
                    dialogueOpen = false;
                }
            }

            // Bouton "Fermer" — toujours visible
            if (GUI.Button(new Rect(px + pw - 200, py + ph - 55, 180, 40), "Fermer"))
                dialogueOpen = false;
        }
    }
}
