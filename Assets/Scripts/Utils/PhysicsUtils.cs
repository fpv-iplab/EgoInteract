using UnityEngine;

public static class PhysicsUtils
{
    /// <summary>
    /// Controlla se un ray/linea tra due punti passa per un oggetto specifico.
    /// </summary>
    public static bool DoesRayPassThroughObject(
        Vector3 startPoint,
        Vector3 endPoint,
        GameObject target
    )
    {
        Vector3 direction = (endPoint - startPoint).normalized;
        float distance = Vector3.Distance(startPoint, endPoint);

        // Lancia il raggio e ottiene tutti gli oggetti colpiti
        RaycastHit[] hits = Physics.RaycastAll(startPoint, direction, distance);

        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject == target)
            {
                return true; // Il raggio passa per l’oggetto target
            }
        }

        return false; // Nessun impatto con il target
    }
}
