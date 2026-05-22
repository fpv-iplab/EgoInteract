using UnityEditor;
using UnityEngine;

public class MoveToCentroid : MonoBehaviour
{
    [Header("Configurazione")]
    [Tooltip("Oggetto figlio con mesh da spostare (se null, usa il primo figlio trovato)")]
    public GameObject targetObject;

    /// <summary>
    /// Trova il primo oggetto figlio che ha un MeshFilter
    /// </summary>
    public GameObject FindChildWithMesh()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();

        foreach (MeshFilter mf in meshFilters)
        {
            if (mf.gameObject != this.gameObject) // Escludi se stesso
            {
                return mf.gameObject;
            }
        }

        Debug.LogWarning("Nessun oggetto figlio con MeshFilter trovato!");
        return null;
    }

    /// <summary>
    /// Calcola il centroide dei vertici del mesh e sposta l'oggetto
    /// </summary>
    public void MoveTargetToCentroid()
    {
        GameObject target = targetObject;
        if (target == null)
        {
            target = FindChildWithMesh();
        }

        if (target == null)
        {
            Debug.LogError("Target object non trovato!");
            return;
        }

        MeshFilter meshFilter = target.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("MeshFilter o Mesh non trovato sull'oggetto target!");
            return;
        }

        // Calcola il centroide dei vertici
        Vector3 centroid = CalculateVertexCentroid(meshFilter.sharedMesh);

        // Converti in coordinate world space
        Vector3 worldCentroid = target.transform.TransformPoint(centroid);

        // Registra l'operazione per l'Undo
        Undo.RecordObject(target.transform, "Move to Centroid");

        target.transform.SetParent(null); // Assicura che l'oggetto non sia figlio di altri oggetti

        transform.position = worldCentroid; // Imposta la posizione dell'oggetto

        target.transform.SetParent(transform); // Riassegna l'oggetto come figlio di questo script

        // Marca la scena come modificata
        EditorUtility.SetDirty(target);

        Debug.Log($"Oggetto '{target.name}' spostato al centroide: {worldCentroid}");
    }

    /// <summary>
    /// Calcola il centroide (centro geometrico) di tutti i vertici del mesh
    /// </summary>
    Vector3 CalculateVertexCentroid(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3 sum = Vector3.zero;

        // Somma tutti i vertici
        foreach (Vector3 vertex in vertices)
        {
            sum += vertex;
        }

        // Dividi per il numero di vertici per ottenere la media
        return sum / vertices.Length;
    }

    /// <summary>
    /// Resetta la posizione dell'oggetto all'origine
    /// </summary>
    public void ResetPosition()
    {
        GameObject target = targetObject;
        if (target == null)
        {
            target = FindChildWithMesh();
        }

        if (target != null)
        {
            Undo.RecordObject(target.transform, "Reset Position");
            target.transform.localPosition = Vector3.zero;
            EditorUtility.SetDirty(target);
        }
    }
}

// CUSTOM EDITOR per creare l'interfaccia nell'Inspector
#if UNITY_EDITOR
[CustomEditor(typeof(MoveToCentroid))]
public class MoveToCentroidEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MoveToCentroid script = (MoveToCentroid)base.target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Azioni Editor", EditorStyles.boldLabel);

        if (GUILayout.Button("Sposta al Centroide"))
        {
            script.MoveTargetToCentroid();
        }

        if (GUILayout.Button("Reset Posizione"))
        {
            script.ResetPosition();
        }

        EditorGUILayout.Space();

        // Mostra informazioni sul target
        GameObject currentTarget = script.targetObject;
        if (currentTarget == null)
        {
            currentTarget = script.FindChildWithMesh();
        }

        if (currentTarget != null)
        {
            EditorGUILayout.LabelField("Target corrente:", currentTarget.name);
            MeshFilter mf = currentTarget.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                EditorGUILayout.LabelField(
                    "Vertici nel mesh:",
                    mf.sharedMesh.vertexCount.ToString()
                );
            }
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Nessun target trovato. Assicurati che ci sia un oggetto figlio con MeshFilter.",
                MessageType.Warning
            );
        }
    }
}
#endif
