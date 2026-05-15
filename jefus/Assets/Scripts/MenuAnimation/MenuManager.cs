using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum Languages
{
    FR,
    EN
}

public class MenuManager : Singleton<MenuManager>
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

    public Action<Languages> LanguageChanged;
    public Languages GetCurrentLanguage => (Languages)PlayerPrefs.GetInt("Langue");

    protected override void Awake()
    {
        base.Awake();
        if (menuCanvas == null)
            menuCanvas = gameObject;

        if (panelOptions != null)
            panelOptions.SetActive(false);
    }

    public void OnEnable()
    {
        Time.timeScale = 0;
    }

    void Start()
    {
        if (volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat("VolumeMusique", 1f);
            volumeSlider.onValueChanged.AddListener(delegate { SetVolume(); });
        }

        if (musiqueMenu != null && volumeSlider != null)
            musiqueMenu.volume = volumeSlider.value;

        if (sliderSFX == null)
            throw new Exception("sliderSFX null");
        
        sliderSFX.value = PlayerPrefs.GetFloat("VolumeSFX", 1f);
        sliderSFX.onValueChanged.AddListener(delegate { SetVolumeSFX(); });

        if (toggleFullScreen != null)
            toggleFullScreen.isOn = Screen.fullScreen;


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
        PlayerPrefs.SetFloat("VolumeSFX", sliderSFX.value);
        SoundManager.Instance.SfxVolume = sliderSFX.value;
    }

    public void ToggleFullScreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        PlayerPrefs.SetInt("FullScreen", Screen.fullScreen ? 1 : 0);
    }

    public void LangueFR()
    {
        PlayerPrefs.SetInt("Langue", (int)Languages.FR);
        LanguageChanged.Invoke(Languages.FR);
    }

    public void LangueEN()
    {
        PlayerPrefs.SetInt("Langue", (int)Languages.EN);
        LanguageChanged.Invoke(Languages.EN);
    }

    public void OuvrirOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(true);
    }

    public void FermerOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(false);
        PlayerPrefs.Save();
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