using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawnManager : MonoBehaviour
{
    private static PlayerSpawnManager instance;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 1. Trouver le SpawnPoint et s'y t�l�porter
        GameObject spawnPoint = GameObject.FindWithTag("SpawnPoint");
        if (spawnPoint != null)
        {
            transform.position = spawnPoint.transform.position;
        }

        // 2. Trouver la cam�ra de la nouvelle sc�ne et la forcer � suivre le h�ros
        CameraFollow camFollow = Object.FindFirstObjectByType<CameraFollow>();
        if (camFollow != null)
        {
            camFollow.target = this.transform;
            camFollow.SnapToTarget(); // On utilise ta m�thode pour �viter un mouvement de cam�ra brusque !
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}