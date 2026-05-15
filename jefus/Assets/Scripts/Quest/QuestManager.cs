using UnityEngine;

/// <summary>
/// Gère l'état des trois quêtes et les bonus permanents du joueur.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    private enum QuestProgress { NotStarted, InProgress, Complete }

    [Header("Quête 1 — Zombie")]
    [SerializeField] private string targetMonsterTag    = "Zombie";
    [SerializeField] private int    killsRequired       = 1;

    [Header("Quête 2 — Gobelin")]
    [SerializeField] private string quest2MonsterTag    = "Goblin";
    [SerializeField] private int    quest2KillsRequired = 1;

    [Header("Quête 3 — Roi des Zombies")]
    [SerializeField] private string quest3MonsterTag    = "ZombieKing";

    private QuestProgress quest1Progress;
    private QuestProgress quest2Progress;
    private QuestProgress quest3Progress;
    private int killCount;
    private int quest2KillCount;
    private int permanentBonusPA;
    private int permanentBonusDamage;

    // Propriétés calculées — aucun attribut supplémentaire
    public bool QuestStarted          => quest1Progress == QuestProgress.InProgress;
    public bool QuestComplete         => quest1Progress == QuestProgress.Complete;
    public int  KillCount             => killCount;
    public int  KillsRequired         => killsRequired;
    public bool Quest2Started         => quest2Progress == QuestProgress.InProgress;
    public bool Quest2Complete        => quest2Progress == QuestProgress.Complete;
    public int  Quest2KillCount       => quest2KillCount;
    public int  Quest2KillsRequired   => quest2KillsRequired;
    public bool Quest3Accepted        => quest3Progress == QuestProgress.InProgress;
    public bool Quest3Complete        => quest3Progress == QuestProgress.Complete;
    public int  PermanentBonusPA      => permanentBonusPA;
    public int  PermanentBonusDamage  => permanentBonusDamage;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        //DontDestroyOnLoad(gameObject);
    }

    public void StartQuest()
    {
        if (quest1Progress != QuestProgress.NotStarted) return;
        quest1Progress = QuestProgress.InProgress;
        Debug.Log($"[QuestManager] Quête 1 démarrée : vaincre {targetMonsterTag} {killsRequired} fois !");
    }

    public void StartQuest2()
    {
        if (quest1Progress != QuestProgress.Complete)  return;
        if (quest2Progress != QuestProgress.NotStarted) return;
        quest2Progress = QuestProgress.InProgress;
        Debug.Log($"[QuestManager] Quête 2 démarrée : vaincre {quest2MonsterTag} !");
    }

    public void AcceptQuest3()
    {
        if (quest2Progress != QuestProgress.Complete)   return;
        if (quest3Progress != QuestProgress.NotStarted) return;
        quest3Progress = QuestProgress.InProgress;
    }

    public void ForceCompleteQuest3()
    {
        if (quest3Progress == QuestProgress.Complete) return;
        quest3Progress   = QuestProgress.Complete;
        permanentBonusPA += 1;
        Debug.Log("[QuestManager] Quête 3 forcée terminée ! +1 PA permanent.");
    }

    public void OnMonsterKilled(string monsterTag)
    {
        HandleQuest1Kill(monsterTag);
        HandleQuest2Kill(monsterTag);
        HandleQuest3Kill(monsterTag);
    }

    private void HandleQuest1Kill(string tag)
    {
        if (quest1Progress != QuestProgress.InProgress || tag != targetMonsterTag) return;
        killCount++;
        Debug.Log($"[QuestManager] Q1 : {killCount}/{killsRequired}");
        if (killCount < killsRequired) return;
        quest1Progress   = QuestProgress.Complete;
        permanentBonusPA += 1;
        Debug.Log("[QuestManager] Quête 1 terminée ! +1 PA permanent.");
    }

    private void HandleQuest2Kill(string tag)
    {
        if (quest2Progress != QuestProgress.InProgress || tag != quest2MonsterTag) return;
        quest2KillCount++;
        Debug.Log($"[QuestManager] Q2 : {quest2KillCount}/{quest2KillsRequired}");
        if (quest2KillCount < quest2KillsRequired) return;
        quest2Progress       = QuestProgress.Complete;
        permanentBonusDamage += 5;
        Debug.Log("[QuestManager] Quête 2 terminée ! +5 dégâts permanent.");
    }

    private void HandleQuest3Kill(string tag)
    {
        if (quest3Progress != QuestProgress.InProgress || tag != quest3MonsterTag) return;
        quest3Progress   = QuestProgress.Complete;
        permanentBonusPA += 1;
        Debug.Log("[QuestManager] Quête 3 terminée ! +1 PA permanent.");
    }
}
