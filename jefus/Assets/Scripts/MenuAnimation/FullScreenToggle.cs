using UnityEngine;
using UnityEngine.UI;

// Attache ce script directement sur le GameObject Toggle_FullScreen.
// Il gere le basculement plein ecran / fenetre de facon autonome,
// sans passer par MenuManager (evite les problemes de Singleton null).
[RequireComponent(typeof(Toggle))]
public class FullScreenToggle : MonoBehaviour
{
    void Start()
    {
        Toggle toggle = GetComponent<Toggle>();

        // Charge l'etat sauvegarde (par defaut : etat actuel de l'ecran)
        bool isFullScreen = PlayerPrefs.GetInt("FullScreen", Screen.fullScreen ? 1 : 0) == 1;
        Screen.fullScreen = isFullScreen;

        // Met a jour le toggle sans declencher l'evenement
        toggle.SetIsOnWithoutNotify(isFullScreen);

        // Connecte le toggle
        toggle.onValueChanged.AddListener(OnToggleChanged);
    }

    private void OnToggleChanged(bool isFullScreen)
    {
        Screen.fullScreen = isFullScreen;
        PlayerPrefs.SetInt("FullScreen", isFullScreen ? 1 : 0);
        Debug.Log("[FullScreen] " + (isFullScreen ? "Plein ecran" : "Fenetre"));
    }
}
