using UnityEngine;

public class PlayerStatsManager : MonoBehaviour
{
    public static PlayerStatsManager Instance { get; private set; }

    // Fired after each level-up, passes the new level reached
    public static event System.Action<int> OnLevelUp;

    public int Kills { get; private set; }
    public int Deaths { get; private set; }
    public float TimePlayed { get; private set; }
    public int DamageDealt { get; private set; }
    public int DamageTaken { get; private set; }
    public float KDRatio => Deaths == 0 ? Kills : Kills / (float)Deaths;

    public int Level { get; private set; } = 1;
    public int CurrentXP { get; private set; }
    // Each level requires 500 XP more than the previous
    public int XPForNextLevel => Level * 500;

    private const int XP_PER_KILL = 500;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        TimePlayed += Time.deltaTime;
    }

    public void RegisterKill()
    {
        Kills++;
        CurrentXP += XP_PER_KILL;
        CheckLevelUp();
    }

    public void RegisterDeath() => Deaths++;
    public void AddDamageDealt(int amount) => DamageDealt += Mathf.Max(0, amount);
    public void AddDamageTaken(int amount) => DamageTaken += Mathf.Max(0, amount);

    private void CheckLevelUp()
    {
        while (CurrentXP >= XPForNextLevel)
        {
            CurrentXP -= XPForNextLevel;
            Level++;
            ApplyLevelUpBonus();
            OnLevelUp?.Invoke(Level);
            Debug.Log($"[Stats] Niveau {Level} atteint ! +{Level - 1} PM, +{Level - 1} PA");
        }
    }

    // Rewards scale with the level reached: reaching level N grants (N-1) bonus PM and PA
    private void ApplyLevelUpBonus()
    {
        int bonus = Level - 1;
        HeroVisual hero = FindFirstObjectByType<HeroVisual>();
        hero?.AddPermanentStats(extraPM: bonus, extraPA: bonus);
    }
}
