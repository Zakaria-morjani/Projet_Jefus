using UnityEngine;

// Gère le PNJ sur la map :
//   - "?" au-dessus du PNJ (World Space, déjà configuré dans la scène)
//   - Bouton "Parler" en bas à gauche quand le héros est proche (comme "Lancer le combat")
//   - Panel de dialogue centré — gère les deux quêtes en séquence
public class NPCInteract : MonoBehaviour
{
    [Header("Références scène")]
    [SerializeField] private GameObject heroObject;

    [Header("Visuel PNJ")]
    [SerializeField] private GameObject questionMark;

    [Header("Paramètres")]
    [SerializeField] private float interactRadius = 2.5f;
    [SerializeField] private string npcName = "Villageois";

    private bool isNear              = false;
    private bool dialogueOpen        = false;
    private bool rewardSoundPlayed   = false; // son quête 1 — joué une seule fois
    private bool reward2SoundPlayed  = false; // son quête 2 — joué une seule fois

    // ── Textes quête 1 ───────────────────────────────────────────────────────
    private const string TexteQ1Dispo =
        "Aventurier ! Un Zombie dangereux rôde dans la région.\n" +
        "Vaincs-le 3 fois pour prouver ta valeur !\n" +
        "Je te récompenserai d'un bonus permanent !";

    // Affiché après Q1 terminée, avant que Q2 soit acceptée
    private const string TexteQ1TermineeQ2Dispo =
        "Bravo ! Tu as vaincu le Zombie 3 fois.\n" +
        "Voici ta récompense : +1 PA pour tous tes combats !\n\n" +
        "Nouvelle mission : le Gobelin menace la région.\n" +
        "Vaincs-le et tu gagneras +5 dégâts permanent !";

    // ── Textes quête 2 ───────────────────────────────────────────────────────
    private const string TexteQ2Terminee =
        "Incroyable ! Tu as vaincu le Gobelin !\n" +
        "Tu as gagné +5 dégâts permanents pour tous tes combats.\n" +
        "Merci, aventurier !";

    void Update()
    {
        if (heroObject == null || QuestManager.Instance == null) return;

        float dist = Vector2.Distance(transform.position, heroObject.transform.position);
        isNear = dist <= interactRadius;

        if (!isNear) dialogueOpen = false;

        // Le "?" disparaît uniquement quand LES DEUX quêtes sont terminées
        if (questionMark != null)
            questionMark.SetActive(!QuestManager.Instance.Quest2Complete);
    }

    void OnGUI()
    {
        if (QuestManager.Instance == null) return;

        if (isNear && !dialogueOpen)
        {
            if (GUI.Button(new Rect(10, Screen.height - 60, 150, 40), "Parler"))
                dialogueOpen = true;
        }

        if (!dialogueOpen) return;

        QuestManager q = QuestManager.Instance;

        // Sons de récompense — joués une seule fois à l'ouverture du dialogue de fin
        if (q.QuestComplete && !rewardSoundPlayed)
        {
            rewardSoundPlayed = true;
            SoundManager.Instance?.PlayQuestComplete();
        }
        if (q.Quest2Complete && !reward2SoundPlayed)
        {
            reward2SoundPlayed = true;
            SoundManager.Instance?.PlayQuestComplete();
        }

        float pw = 420f;
        float ph = 220f;
        float px = (Screen.width  - pw) / 2f;
        float py = (Screen.height - ph) / 2f;

        GUI.Box(new Rect(px, py, pw, ph), npcName);

        // ── Choix du texte selon l'état des quêtes ───────────────────────────
        string texte;
        if (q.Quest2Complete)
            texte = TexteQ2Terminee;
        else if (q.Quest2Started)
            texte = $"Le Gobelin est encore dangereux...\nVictoires : {q.Quest2KillCount} / {q.Quest2KillsRequired}\nContinue !";
        else if (q.QuestComplete)
            texte = TexteQ1TermineeQ2Dispo;
        else if (q.QuestStarted)
            texte = $"Le Zombie est encore dangereux...\nVictoires : {q.KillCount} / {q.KillsRequired}\nContinue !";
        else
            texte = TexteQ1Dispo;

        GUI.Label(new Rect(px + 20, py + 40, pw - 40, ph - 100), texte);

        // ── Bouton "Accepter" quête 1 ────────────────────────────────────────
        if (!q.QuestStarted && !q.QuestComplete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête"))
            {
                q.StartQuest();
                dialogueOpen = false;
            }
        }

        // ── Bouton "Accepter" quête 2 (Q1 terminée, Q2 pas encore commencée) ─
        if (q.QuestComplete && !q.Quest2Started && !q.Quest2Complete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête 2"))
            {
                q.StartQuest2();
                dialogueOpen = false;
            }
        }

        // ── Bouton "Fermer" — toujours visible ───────────────────────────────
        if (GUI.Button(new Rect(px + pw - 200, py + ph - 55, 180, 40), "Fermer"))
            dialogueOpen = false;
    }
}
