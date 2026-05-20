using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CombatHUDManager))]
public class CombatButtonController : MonoBehaviour
{
    [SerializeField] private Button[] spellButtons;
    [SerializeField] private Button endTurnButton;

    public Button[] SpellButtons => spellButtons;
    public Button   EndTurnButton => endTurnButton;

    void Awake()
    {
        DisableAll();
    }

    public void DisableAll()
    {
        foreach (Button btn in spellButtons)
            if (btn != null) btn.interactable = false;
        if (endTurnButton != null) endTurnButton.interactable = false;
    }

    public void RefreshButtons(int remainingPA, int remainingPM, HeroVisual hero, int heroMaxHealth)
    {
        if (endTurnButton != null) endTurnButton.interactable = true;
        SetAttackButton(remainingPA);
        SetHealButton(remainingPA, hero, heroMaxHealth);
        SetConvertButton(remainingPM);
        SetDefenseButton(remainingPA, hero);
        if (spellButtons.Length > 4 && spellButtons[4] != null) spellButtons[4].interactable = false;
    }

    private void SetAttackButton(int remainingPA)
    {
        if (spellButtons.Length > 0 && spellButtons[0] != null)
            spellButtons[0].interactable = remainingPA >= 1;
    }

    private void SetHealButton(int remainingPA, HeroVisual hero, int maxHealth)
    {
        if (spellButtons.Length <= 1 || spellButtons[1] == null) return;
        spellButtons[1].interactable = hero != null && remainingPA >= 2 && hero.health < maxHealth;
    }

    private void SetConvertButton(int remainingPM)
    {
        if (spellButtons.Length > 2 && spellButtons[2] != null)
            spellButtons[2].interactable = remainingPM >= 3;
    }

    private void SetDefenseButton(int remainingPA, HeroVisual hero)
    {
        if (spellButtons.Length > 3 && spellButtons[3] != null)
            spellButtons[3].interactable = remainingPA >= 1 && hero != null && !hero.isDefending;
    }
}
