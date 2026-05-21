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

    private float _tempVolMusique;
    private float _tempVolSFX;
    private int _tempLangue;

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

        if (musiqueMenu != null)
        {
            AudioClip debut = Resources.Load<AudioClip>("debut");
            if (debut != null)
            {
                musiqueMenu.clip = debut;
                musiqueMenu.Play();
            }
            if (volumeSlider != null)
                musiqueMenu.volume = volumeSlider.value;
        }

        if (sliderSFX == null)
            throw new Exception("sliderSFX null");
        
        sliderSFX.value = PlayerPrefs.GetFloat("VolumeSFX", 1f);
        sliderSFX.onValueChanged.AddListener(delegate { SetVolumeSFX(); });

        if (toggleFullScreen != null)
        {
            // Applique la preference sauvegardee
            bool savedFullScreen = PlayerPrefs.GetInt("FullScreen", Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = savedFullScreen;
            toggleFullScreen.isOn = savedFullScreen;
            // Connecte le toggle : chaque clic bascule plein ecran / fenetré
            toggleFullScreen.onValueChanged.AddListener(SetFullScreen);
        }
    }

    public void SetVolume()
    {
        if (musiqueMenu != null && volumeSlider != null)
        {
            musiqueMenu.volume = volumeSlider.value;
            //PlayerPrefs.SetFloat("VolumeMusique", volumeSlider.value);
        }
    }

    public void SetVolumeSFX()
    {

       // PlayerPrefs.SetFloat("VolumeSFX", sliderSFX.value);
        SoundManager.Instance.SfxVolume = sliderSFX.value;
    }

    // Appele par le Toggle (onValueChanged) — isFullScreen = etat du toggle
    public void SetFullScreen(bool isFullScreen)
    {
        Screen.fullScreen = isFullScreen;
        PlayerPrefs.SetInt("FullScreen", isFullScreen ? 1 : 0);
    }

    // Garde l'ancienne methode au cas ou elle est appelee dans l'Inspecteur
    public void ToggleFullScreen()
    {
        SetFullScreen(!Screen.fullScreen);
        if (toggleFullScreen != null) toggleFullScreen.isOn = Screen.fullScreen;
    }

    public void LangueFR()
    {
        //PlayerPrefs.SetInt("Langue", (int)Languages.FR);
        LanguageChanged?.Invoke(Languages.FR);
    }

    public void LangueEN()
    {
        //PlayerPrefs.SetInt("Langue", (int)Languages.EN);
        LanguageChanged?.Invoke(Languages.EN);
    }

    public void OuvrirOptions()
    {
        if (panelOptions != null) panelOptions.SetActive(true);
        _tempVolMusique = PlayerPrefs.GetFloat("VolumeMusique", 1f);
        _tempVolSFX = PlayerPrefs.GetFloat("VolumeSFX", 1f);
        _tempLangue = PlayerPrefs.GetInt("Langue", 0);
    }

    public void FermerOptions()
    {
        if (panelOptions == null) return;

        // Restaurer les anciennes valeurs
        volumeSlider.value = _tempVolMusique;
        sliderSFX.value = _tempVolSFX;

        if (musiqueMenu != null)
            musiqueMenu.volume = _tempVolMusique;
        SoundManager.Instance.SfxVolume = _tempVolSFX;

        LanguageChanged?.Invoke((Languages)_tempLangue);

        panelOptions.SetActive(false);
        //if (panelOptions != null) panelOptions.SetActive(false);
        //PlayerPrefs.Save();
    }

    public void JouerClicked()
    {
        if (musiqueMenu != null) musiqueMenu.Stop();
        Time.timeScale = 1f;
        PlayerPrefs.Save();
        if (menuCanvas != null) menuCanvas.SetActive(false);
    }

    //public void QuitterClicked()
    //{
    //    PlayerPrefs.Save();
    //    Application.Quit();
    //}
    public void QuitterClicked()
    {
        PlayerPrefs.Save();
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }

    public void ConfirmerOptions()
    {
        Debug.Log("ConfirmerOptions appele !");  // ← ajoute ça
        // Sauvegarder toutes les valeurs
        PlayerPrefs.SetFloat("VolumeMusique", volumeSlider.value);
        PlayerPrefs.SetFloat("VolumeSFX", sliderSFX.value);
        PlayerPrefs.SetInt("Langue", (int)GetCurrentLanguage);
        PlayerPrefs.Save();
        Debug.Log("Avant SetActive false");  // ← ajoute ça
        if (panelOptions != null) panelOptions.SetActive(false);

        Debug.Log("panelOptions name: " + panelOptions.name + " | activeSelf: " + panelOptions.activeSelf);
        if (panelOptions != null) panelOptions.SetActive(false);
        Debug.Log("après SetActive false, activeSelf: " + panelOptions.activeSelf);
    }
}