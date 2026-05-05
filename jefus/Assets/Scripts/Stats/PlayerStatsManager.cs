using UnityEngine;

public class PlayerStatsManager : MonoBehaviour
{
    public static PlayerStatsManager Instance { get; private set; }

    public int   Kills        { get; private set; }
    public int   Deaths       { get; private set; }
    public float TimePlayed   { get; private set; }
    public int   DamageDealt  { get; private set; }
    public int   DamageTaken  { get; private set; }
    public float KDRatio      => Deaths == 0 ? Kills : Kills / (float)Deaths;

    public int Level          { get; private set; } = 1;
    public int CurrentXP      { get; private set; }
    public int XPForNextLevel => Level * 500;

    private const int XP_PER_KILL = 500;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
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

    public void RegisterDeath()           => Deaths++;
    public void AddDamageDealt(int amount) => DamageDealt += Mathf.Max(0, amount);
    public void AddDamageTaken(int amount) => DamageTaken += Mathf.Max(0, amount);

    private void CheckLevelUp()
    {
        while (CurrentXP >= XPForNextLevel)
        {
            CurrentXP -= XPForNextLevel;
            Level++;
            ApplyLevelUpBonus();
            Debug.Log($"[Stats] Niveau {Level} atteint ! +1 PM, +1 PA");
        }
    }

    private void ApplyLevelUpBonus()
    {
        HeroVisual hero = FindFirstObjectByType<HeroVisual>();
        hero?.AddPermanentStats(extraPM: 1, extraPA: 1);
    }
}
