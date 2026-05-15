using System;
using TMPro;
using UnityEngine;

public class LangueTraduction : MonoBehaviour
{
    [SerializeField] string _textFr = "";
    [SerializeField] string _textEn = "";
    TMP_Text _text;

    void Start()
    {
        _text = GetComponent<TMP_Text>();

        handleLanguageChanged(MenuManager.Instance.GetCurrentLanguage);
        MenuManager.Instance.LanguageChanged += handleLanguageChanged;
    }

    private void handleLanguageChanged(Languages newLanguage)
    {
        switch (newLanguage)
        {
            case Languages.FR:
                _text.text = _textFr;
                break;
            case Languages.EN:
                _text.text = _textEn;
                break;
            default:
                throw new Exception("Language unavailable");
        }
    }
}
