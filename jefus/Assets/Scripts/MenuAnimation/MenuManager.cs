using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject panelOptions;
    public GameObject menuCanvas;

    [Header("Audio")]
    public AudioSource musiqueMenu;
    public Slider volumeSlider;
    public Slider sliderSFX;

    [Header("Affichage")]
    public Toggle toggleFullScreen;

    public void OnEnable()
    {
        Time.timeScale = 0;
    }

    void Start()
    {
        if (panelOptions != null) panelOptions.SetActive(false);
        if (musiqueMenu != null && volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat("VolumeMusique", 1f);
            musiqueMenu.volume = volumeSlider.value;
            volumeSlider.onValueChanged.AddListener(delegate { SetVolume(); });
        }
        if (sliderSFX != null)
            sliderSFX.value = PlayerPrefs.GetFloat("VolumeSFX", 1f);
        if (toggleFullScreen != null)
            toggleFullScreen.isOn = Screen.fullScreen;

        if (menuCanvas == null)
            menuCanvas = gameObject;

        if (panelOptions != null) panelOptions.SetActive(false);
        // ... reste du code
    }

    public void SetVolume()
    {
        if (musiqueMenu != null && volumeSlider != null)
        {
            musiqueMenu.volume = volumeSlider.value;
            PlayerPrefs.SetFloat("VolumeMusique", volumeSlider.value);
        }
    }

    public void SetVolumeSFX()
    {
        if (sliderSFX != null)
            PlayerPrefs.SetFloat("VolumeSFX", sliderSFX.value);
    }

    public void ToggleFullScreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        PlayerPrefs.SetInt("FullScreen", Screen.fullScreen ? 1 : 0);
    }

    public void LangueFR()
    {
        PlayerPrefs.SetString("Langue", "FR");
    }

    public void LangueEN()
    {
        PlayerPrefs.SetString("Langue", "EN");
    }

    public void OuvrirOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(true);
    }

    public void FermerOptions()
    {
        if (panelOptions != null)
        {
            if (panelOptions != null) panelOptions.SetActive(false);
            PlayerPrefs.Save();
        }
    }

    public void JouerClicked()
    {
        if (musiqueMenu != null) musiqueMenu.Stop();
        Time.timeScale = 1f;
        PlayerPrefs.Save();
        if (menuCanvas != null) menuCanvas.SetActive(false);
    }

    public void QuitterClicked()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }
}