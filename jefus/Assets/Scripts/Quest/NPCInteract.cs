using UnityEngine;

/// <summary>
/// Gère l'interaction avec le PNJ : proximité, dialogue multi-étapes et lancement du combat boss.
/// </summary>
public class NPCInteract : MonoBehaviour
{
    [Header("Références scène")]
    [SerializeField] private GameObject heroObject;
    [SerializeField] private GameObject questionMark;
    [SerializeField] private GameObject zombieKingObject;

    [Header("Paramètres")]
    [SerializeField] private float  interactRadius = 2.5f;
    [SerializeField] private string npcName        = "Villageois";

    private bool isNear;
    private bool dialogueOpen;
    private bool confirmPanelOpen;
    private bool rewardSoundPlayed;
    private bool reward2SoundPlayed;
    private bool reward3SoundPlayed;
    private bool quest3RewardShown;
    private int  currentDialogueStep;

    private void Update()
    {
        if (questionMark != null && QuestManager.Instance != null)
        {
            QuestManager q = QuestManager.Instance;
            bool entreQuetes = !q.QuestStarted && !q.Quest2Started && !q.Quest3Accepted && !q.Quest3Complete;
            questionMark.SetActive(entreQuetes);
        }

        if (heroObject == null || QuestManager.Instance == null) return;
        isNear = Vector2.Distance(transform.position, heroObject.transform.position) <= interactRadius;
        if (!isNear) { dialogueOpen = false; confirmPanelOpen = false; currentDialogueStep = 0; }
    }

    private void OnGUI()
    {
        if (QuestManager.Instance == null) return;
        if (isNear && !dialogueOpen && !confirmPanelOpen)
            if (GUI.Button(new Rect(10, Screen.height - 60, 150, 40), "Parler")) dialogueOpen = true;
        if (dialogueOpen)     DrawDialogue();
        if (confirmPanelOpen) DrawConfirmPanel();
    }

    private void DrawDialogue()
    {
        QuestManager q = QuestManager.Instance;
        PlayRewardSoundOnce(q);
        Rect box      = CenteredRect(420f, 220f);
        Rect btnLeft  = new Rect(box.x + 20,              box.y + box.height - 55, 180, 40);
        Rect btnRight = new Rect(box.x + box.width - 200, box.y + box.height - 55, 180, 40);
        GUI.Box(box, npcName);
        GUI.Label(new Rect(box.x + 20, box.y + 40, box.width - 40, box.height - 100), GetDialogueText(q));
        DrawContextButton(q, btnLeft);
        if (GUI.Button(btnRight, "Fermer")) { dialogueOpen = false; currentDialogueStep = 0; }
    }

    private string GetDialogueText(QuestManager q)
    {
        if (q.Quest3Complete) return (currentDialogueStep == 0 && !quest3RewardShown) ? QuestDialogues.Q3Terminee : QuestDialogues.Q3Portail;
        if (q.Quest3Accepted) return QuestDialogues.Q3EnAttente;
        if (q.Quest2Complete) return currentDialogueStep == 0 ? QuestDialogues.Q2Recompense      : QuestDialogues.Q2NouvelleMission;
        if (q.Quest2Started)  return $"Le Gobelin est encore dangereux...\nVictoires : {q.Quest2KillCount} / {q.Quest2KillsRequired}\nContinue !";
        if (q.QuestComplete)  return currentDialogueStep == 0 ? QuestDialogues.Q1Recompense      : QuestDialogues.Q1NouvelleMission;
        if (q.QuestStarted)   return $"Le Zombie est encore dangereux...\nVictoires : {q.KillCount} / {q.KillsRequired}\nContinue !";
        return QuestDialogues.Q1Disponible;
    }

    private void DrawContextButton(QuestManager q, Rect zone)
    {
        if (q.Quest3Complete)                                               DrawQ3CompleteNext(zone);
        else if (!q.QuestStarted && !q.QuestComplete)                      DrawAcceptQ1Button(q, zone);
        else if (q.QuestComplete  && !q.Quest2Started && !q.Quest2Complete) DrawNextOrAcceptQ2Button(q, zone);
        else if (q.Quest2Complete && !q.Quest3Accepted)                    DrawNextOrAcceptQ3Button(q, zone);
        else if (q.Quest3Accepted)                                          DrawFightButton(zone);
    }

    private void DrawQ3CompleteNext(Rect zone)
    {
        if (currentDialogueStep == 0 && !quest3RewardShown && GUI.Button(zone, "Suivant"))
        {
            currentDialogueStep = 1;
            quest3RewardShown = true;
        }
    }

    private void DrawAcceptQ1Button(QuestManager q, Rect zone)
    {
        if (GUI.Button(zone, "Accepter la quête")) { q.StartQuest(); dialogueOpen = false; }
    }

    private void DrawNextOrAcceptQ2Button(QuestManager q, Rect zone)
    {
        if (currentDialogueStep == 0) { if (GUI.Button(zone, "Suivant")) currentDialogueStep = 1; return; }
        if (GUI.Button(zone, "Accepter la quête 2")) { q.StartQuest2(); dialogueOpen = false; currentDialogueStep = 0; }
    }

    private void DrawNextOrAcceptQ3Button(QuestManager q, Rect zone)
    {
        if (currentDialogueStep == 0) { if (GUI.Button(zone, "Suivant")) currentDialogueStep = 1; return; }
        if (GUI.Button(zone, "Accepter la quête 3")) { q.AcceptQuest3(); dialogueOpen = false; confirmPanelOpen = true; currentDialogueStep = 0; }
    }

    private void DrawFightButton(Rect zone)
    {
        if (GUI.Button(zone, "Combattre")) { dialogueOpen = false; confirmPanelOpen = true; }
    }

    private void DrawConfirmPanel()
    {
        Rect box = CenteredRect(380f, 160f);
        GUI.Box(box, "Confirmation");
        GUI.Label(new Rect(box.x + 20, box.y + 35, box.width - 40, 60), "Veux-tu affronter le Roi des Zombies ?\nAssure-toi d'être prêt !");
        if (GUI.Button(new Rect(box.x + 20,              box.y + box.height - 55, 150, 40), "Combattre"))
            { confirmPanelOpen = false; GridCombatManager.Instance?.StartCombatWithMonster(zombieKingObject); }
        if (GUI.Button(new Rect(box.x + box.width - 170, box.y + box.height - 55, 150, 40), "Pas maintenant"))
            confirmPanelOpen = false;
    }

    private void PlayRewardSoundOnce(QuestManager q)
    {
        if (q.QuestComplete  && !rewardSoundPlayed)  { rewardSoundPlayed  = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }
        if (q.Quest2Complete && !reward2SoundPlayed) { reward2SoundPlayed = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }
        if (q.Quest3Complete && !reward3SoundPlayed) { reward3SoundPlayed = true; SoundManager.Instance?.StopAndPlayQuestComplete(); }
    }

    private Rect CenteredRect(float w, float h) =>
        new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
}
