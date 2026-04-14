using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public TextMeshProUGUI turnTextPlayer;
    public TextMeshProUGUI turnTextEnemy;
    public Button endTurnButton;

    void Awake()
    {
        Instance = this;
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(false);
    }

    void Start()
    {
        PositionUI();

        // Branche le bouton automatiquement
        endTurnButton.onClick.RemoveAllListeners();
        endTurnButton.onClick.AddListener(OnEndTurnButtonClicked);
    }

    void PositionUI()
    {
        // --- Textes en haut au centre ---
        RectTransform rtPlayer = turnTextPlayer.GetComponent<RectTransform>();
        rtPlayer.anchorMin = new Vector2(0.5f, 1f);
        rtPlayer.anchorMax = new Vector2(0.5f, 1f);
        rtPlayer.pivot = new Vector2(0.5f, 1f);
        rtPlayer.anchoredPosition = new Vector2(0, -20f);
        rtPlayer.sizeDelta = new Vector2(400, 60);

        RectTransform rtEnemy = turnTextEnemy.GetComponent<RectTransform>();
        rtEnemy.anchorMin = new Vector2(0.5f, 1f);
        rtEnemy.anchorMax = new Vector2(0.5f, 1f);
        rtEnemy.pivot = new Vector2(0.5f, 1f);
        rtEnemy.anchoredPosition = new Vector2(0, -20f);
        rtEnemy.sizeDelta = new Vector2(400, 60);

        // --- Bouton en bas au centre ---
        RectTransform rtBtn = endTurnButton.GetComponent<RectTransform>();
        rtBtn.anchorMin = new Vector2(0.5f, 0f);
        rtBtn.anchorMax = new Vector2(0.5f, 0f);
        rtBtn.pivot = new Vector2(0.5f, 0f);
        rtBtn.anchoredPosition = new Vector2(0, 20f);
        rtBtn.sizeDelta = new Vector2(200, 50);

        // --- Couleur blanche du bouton ---
        ColorBlock colors = endTurnButton.colors;
        colors.normalColor = Color.white;
        endTurnButton.colors = colors;
    }

    public void ShowPlayerTurn()
    {
        turnTextEnemy.gameObject.SetActive(false);
        turnTextPlayer.gameObject.SetActive(true);
        endTurnButton.interactable = true;
    }

    public void ShowEnemyTurn()
    {
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(true);
        endTurnButton.interactable = false;
    }

    public void HideTurn()
    {
        turnTextPlayer.gameObject.SetActive(false);
        turnTextEnemy.gameObject.SetActive(false);
    }

    public void OnEndTurnButtonClicked()
    {
        CombatManager.Instance.player.EndTurn();
    }
}