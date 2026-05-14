using UnityEngine;

/// <summary>
/// Gestionnaire des effets sonores du combat (attaque, mort, victoire).
/// Même pattern singleton que MusicPlayer — à placer sur un GameObject dans la scène.
/// Les clips doivent être dans Assets/Resources/ et leurs noms renseignés dans l'Inspector.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Noms des fichiers audio dans Assets/Resources/")]
    [SerializeField] private string attackClipName         = "epee";
    [SerializeField] private string attackDistanceClipName = "attackDistance";
    [SerializeField] private string dieClipName            = "die";
    [SerializeField] private string victoryClipName        = "victory";
    [SerializeField] private string questCompleteClipName  = "quest_complete";
    [SerializeField] private string healthClipName         = "health";
    [SerializeField] private string convertirClipName      = "convertir";

    [Header("Volume")]
    [Range(0f, 1f)][field:SerializeField] public float SfxVolume { get; set; } = 1f;

    private AudioSource _audioSource;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        _audioSource = GetComponent<AudioSource>();
    }

    // ─── API publique ────────────────────────────────────────────────────────

    public void PlayAttack()         => Play(attackClipName);
    public void PlayAttackDistance() => Play(attackDistanceClipName);
    public void PlayDie()            => Play(dieClipName);
    public void PlayQuestComplete()  => Play(questCompleteClipName);
    public void buton_Health()       => Play(healthClipName);
    public void button_Convertir()   => Play(convertirClipName);

    public void StopAndPlayQuestComplete()
    {
        _audioSource.Stop();
        Play(questCompleteClipName);
    }

    public void PlayVictory()
    {
        _audioSource.volume = 0.2f;
        Play(victoryClipName, onFinished: RestoreMusicVolume);
    }

    // ─── Interne ─────────────────────────────────────────────────────────────

    private void Play(string clipName, System.Action onFinished = null)
    {
        if (string.IsNullOrEmpty(clipName)) return;

        AudioClip clip = Resources.Load<AudioClip>(clipName);
        if (clip == null)
        {
            Debug.LogWarning($"[SoundManager] Clip introuvable dans Resources : \"{clipName}\"");
            return;
        }

        _audioSource.PlayOneShot(clip, SfxVolume);

        if (onFinished != null)
            StartCoroutine(CallAfter(clip.length, onFinished));
    }

    private System.Collections.IEnumerator CallAfter(float delay, System.Action action)
    {
        yield return new WaitForSeconds(delay);
        action?.Invoke();
    }

    private void RestoreMusicVolume()
    {
        _audioSource.volume = 1f;
    }
}
