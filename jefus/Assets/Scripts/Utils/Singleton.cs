using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Un StaticInstance est une classe qui contient une instance d'elle-même.
/// </summary>
public abstract class StaticInstance<T> : MonoBehaviour where T : MonoBehaviour
{
    public static T Instance { get; protected set; }

    protected virtual void Awake()
    {
        Instance = this as T;
    }

    protected virtual void OnApplicationQuit()
    {
        Instance = null;
        Destroy(gameObject);
    }
}

/// <summary>
/// Un singleton est un objet qui ne peut exister qu'en un seul exemplaire.
/// </summary>
public abstract class Singleton<T> : StaticInstance<T> where T : MonoBehaviour
{
    /// <summary>
    /// Utiliser LazyInstance pour accéder à l'instance dans les fonctions <strong>Awake</strong>. Sinon, utilisez <strong>Instance</strong>.
    /// </summary>
    /// <remarks>
    /// Il est important d'utiliser LazyInstance dans les fonction Awake, car l'ordre d'exécution des Awake est non déterminé.
    /// Donc, si vous utilisez Instance, il se peut que l'instance ne soit pas encore initialisée.
    /// </remarks>
    public static T LazyInstance
    {
        get
        {
            if (Instance == null)
            {
                T[] instances = FindObjectsByType<T>(FindObjectsSortMode.InstanceID);

                if (instances.Length == 0)
                {
                    throw new System.Exception($"No instance of {typeof(T).Name} found in the scene.");
                }

                if (instances.Length > 1)
                {
                    Debug.LogWarning($"Multiple instances of {typeof(T).Name} found in the scene. Using the first one ({instances[0].GetInstanceID()}).");
                }

                Instance = instances[0];
            }
            return Instance;
        }
    }

    protected override void Awake()
    {
        // S'il y a déjà une instance de ce singleton, on détruit l'objet actuel.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Appel de la méthode Awake de StaticInstance.
        base.Awake();
    }
}

/// <summary>
/// Un singleton persistant est un singleton qui ne sera pas détruit lors d'un
/// changement de scène.
/// </summary>
public abstract class PersistentSingleton<T> : Singleton<T> where T : MonoBehaviour
{
    protected override void Awake()
    {
        // Appel de la méthode Awake de Singleton.
        base.Awake();
        // On empèche la destruction de l'objet lors d'un changement de scène.
        DontDestroyOnLoad(gameObject);
    }
}

/// <summary>
/// Un singleton de type ScriptableObject.
/// </summary>
public class ScriptableObjectSingleton<T> : ScriptableObject where T : ScriptableObject
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                T[] assets = Resources.LoadAll<T>("");
                if (assets == null || assets.Length < 1)
                {
                    throw new System.Exception($"No instance of {typeof(T).Name} found in Resources.");
                }
                if (assets.Length > 1)
                {
                    Debug.LogWarning($"Multiple instances of {typeof(T).Name} found in Resources. Using the first one.");
                }
                _instance = assets[0];
            }

            return _instance;
        }
    }
}