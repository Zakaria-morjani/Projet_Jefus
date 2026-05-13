using UnityEngine;

// Gère le PNJ sur la map :
//   - "?" au-dessus du PNJ (World Space, déjà configuré dans la scène)
//   - Bouton "Parler" en bas à gauche quand le héros est proche
//   - Panel de dialogue centré — gère les trois quêtes en séquence
//   - Panel de confirmation pour lancer le combat contre le Roi des Zombies
public class NPCInteract : MonoBehaviour
{
    [Header("Références scène")]
    [SerializeField] private GameObject heroObject;

    [Header("Visuel PNJ")]
    [SerializeField] private GameObject questionMark;

    [Header("Paramètres")]
    [SerializeField] private float interactRadius = 2.5f;
    [SerializeField] private string npcName = "Villageois";

    [Header("Quête 3 — Roi des Zombies")]
    [SerializeField] private GameObject zombieKingObject;
    // Glisse le prefab ZombieKing ici dans l'Inspector Unity

    private bool isNear             = false;
    private bool dialogueOpen       = false;
    private bool confirmPanelOpen   = false; // panel "Veux-tu combattre le Roi ?"
    private bool rewardSoundPlayed  = false;
    private bool reward2SoundPlayed = false;
    private bool reward3SoundPlayed = false;

    // ── Textes quête 1 ───────────────────────────────────────────────────────
    private const string TexteQ1Dispo =
        "Aventurier ! Un Zombie dangereux rôde dans la région.\n" +
        "Vaincs-le une fois pour prouver ta valeur !\n" +
        "Je te récompenserai d'un bonus permanent !";

    private const string TexteQ1TermineeQ2Dispo =
        "Bravo ! Tu as vaincu le Zombie.\n" +
        "Voici ta récompense : +1 PA pour tous tes combats !\n\n" +
        "Nouvelle mission : le Gobelin menace la région.\n" +
        "Vaincs-le et tu gagneras +5 dégâts permanent !";

    // ── Textes quête 2 ───────────────────────────────────────────────────────
    // Affiché après Q2 terminée, avant que Q3 soit acceptée
    private const string TexteQ2TermineeQ3Dispo =
        "Incroyable ! Tu as vaincu le Gobelin !\n" +
        "Tu as gagné +5 dégâts permanents.\n\n" +
        "Mais ce n'est pas fini...\n" +
        "Le Roi des Zombies réclame ta tête. Oses-tu l'affronter ?";

    // ── Textes quête 3 ───────────────────────────────────────────────────────
    private const string TexteQ3EnAttente =
        "Va vaincre le Roi des Zombies !\n" +
        "Reviens me voir après ta victoire.";

    private const string TexteQ3Terminee =
        "Impressionnant ! Tu as vaincu le Roi des Zombies !\n" +
        "Tu as gagné +1 PA permanent.\n\n" +
        "Va traverser le portail pour trouver ton prochain adversaire...\n" +
        "Le boss final t'attend de l'autre côté !";

    void Update()
    {
        if (heroObject == null || QuestManager.Instance == null) return;

        float dist = Vector2.Distance(transform.position, heroObject.transform.position);
        isNear = dist <= interactRadius;

        // Fermer les panels si le héros s'éloigne
        if (!isNear)
        {
            dialogueOpen     = false;
            confirmPanelOpen = false;
        }

        // Le "?" disparaît quand les TROIS quêtes sont terminées
        if (questionMark != null)
            questionMark.SetActive(!QuestManager.Instance.Quest3Complete);
    }

    void OnGUI()
    {
        if (QuestManager.Instance == null) return;

        // ── Bouton "Parler" en bas à gauche ──────────────────────────────────
        if (isNear && !dialogueOpen && !confirmPanelOpen)
        {
            if (GUI.Button(new Rect(10, Screen.height - 60, 150, 40), "Parler"))
                dialogueOpen = true;
        }

        // ── Panel de dialogue principal ───────────────────────────────────────
        if (dialogueOpen)
            DrawDialogue();

        // ── Panel de confirmation combat Q3 ──────────────────────────────────
        if (confirmPanelOpen)
            DrawConfirmPanel();
    }

    void DrawDialogue()
    {
        QuestManager q = QuestManager.Instance;

        // Sons de récompense — joués une seule fois à l'ouverture du dialogue
        if (q.QuestComplete  && !rewardSoundPlayed)  { rewardSoundPlayed  = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }
        if (q.Quest2Complete && !reward2SoundPlayed) { reward2SoundPlayed = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }
        if (q.Quest3Complete && !reward3SoundPlayed) { reward3SoundPlayed = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }

        float pw = 420f;
        float ph = 220f;
        float px = (Screen.width  - pw) / 2f;
        float py = (Screen.height - ph) / 2f;

        GUI.Box(new Rect(px, py, pw, ph), npcName);

        // ── Choix du texte selon l'état des quêtes ───────────────────────────
        string texte;
        if (q.Quest3Complete)
            texte = TexteQ3Terminee;
        else if (q.Quest3Accepted)
            texte = TexteQ3EnAttente;
        else if (q.Quest2Complete)
            texte = TexteQ2TermineeQ3Dispo;
        else if (q.Quest2Started)
            texte = $"Le Gobelin est encore dangereux...\nVictoires : {q.Quest2KillCount} / {q.Quest2KillsRequired}\nContinue !";
        else if (q.QuestComplete)
            texte = TexteQ1TermineeQ2Dispo;
        else if (q.QuestStarted)
            texte = $"Le Zombie est encore dangereux...\nVictoires : {q.KillCount} / {q.KillsRequired}\nContinue !";
        else
            texte = TexteQ1Dispo;

        GUI.Label(new Rect(px + 20, py + 40, pw - 40, ph - 100), texte);

        // ── Bouton Accepter quête 1 ───────────────────────────────────────────
        if (!q.QuestStarted && !q.QuestComplete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête"))
            {
                q.StartQuest();
                dialogueOpen = false;
            }
        }

        // ── Bouton Accepter quête 2 ───────────────────────────────────────────
        if (q.QuestComplete && !q.Quest2Started && !q.Quest2Complete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête 2"))
            {
                q.StartQuest2();
                dialogueOpen = false;
            }
        }

        // ── Bouton Accepter quête 3 → ouvre le panel de confirmation ─────────
        if (q.Quest2Complete && !q.Quest3Accepted && !q.Quest3Complete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Accepter la quête 3"))
            {
                q.AcceptQuest3();
                dialogueOpen     = false;
                confirmPanelOpen = true; // ouvre directement le panel de confirmation
            }
        }

        // ── Bouton Combattre (Q3 acceptée, pas encore gagnée) ────────────────
        if (q.Quest3Accepted && !q.Quest3Complete)
        {
            if (GUI.Button(new Rect(px + 20, py + ph - 55, 180, 40), "Combattre"))
            {
                dialogueOpen     = false;
                confirmPanelOpen = true;
            }
        }

        // ── Bouton Fermer — toujours visible ──────────────────────────────────
        if (GUI.Button(new Rect(px + pw - 200, py + ph - 55, 180, 40), "Fermer"))
            dialogueOpen = false;
    }

    void DrawConfirmPanel()
    {
        float pw = 380f;
        float ph = 160f;
        float px = (Screen.width  - pw) / 2f;
        float py = (Screen.height - ph) / 2f;

        GUI.Box(new Rect(px, py, pw, ph), "Confirmation");

        GUI.Label(
            new Rect(px + 20, py + 35, pw - 40, 60),
            "Veux-tu affronter le Roi des Zombies ?\nAssure-toi d'être prêt !"
        );

        // Bouton "Combattre" — lance le combat immédiatement
        if (GUI.Button(new Rect(px + 20, py + ph - 55, 150, 40), "Combattre"))
        {
            confirmPanelOpen = false;
            GridCombatManager.Instance?.StartCombatWithMonster(zombieKingObject);
        }

        // Bouton "Pas maintenant" — ferme juste le panel, quête reste acceptée
        if (GUI.Button(new Rect(px + pw - 170, py + ph - 55, 150, 40), "Pas maintenant"))
            confirmPanelOpen = false;
    }
}
