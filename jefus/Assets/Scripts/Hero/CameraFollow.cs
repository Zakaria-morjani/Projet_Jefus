using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 5f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }

    // SnapToTarget() téléporte instantanément la caméra sur le joueur.
    // Appelé au début du combat pour que la grille se génère
    // exactement là où le joueur se trouve (sans délai de lerp).
    public void SnapToTarget()
    {
        if (target != null)
            transform.position = target.position + offset;
    }
}