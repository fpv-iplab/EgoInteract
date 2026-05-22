using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[Serializable]
public class StringGameObjectDictionary : SerializableDictionary<string, GameObject> { }

[Serializable]
public class StringFloatDictionary : SerializableDictionary<string, float> { }

[Serializable]
public class StringVector3Dictionary : SerializableDictionary<string, Vector3> { }

public class UtilsFunctions : MonoBehaviour
{
    public static Vector3 CalculateBezierPoint(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;

        Vector3 point = uu * p0; // (1-t)^2 * P0
        point += 2 * u * t * p1; // 2(1-t)t * P1
        point += tt * p2; // t^2 * P2

        return point;
    }

    public static Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform found = FindDeepChild(child, childName);
            if (found != null)
                return found;
        }
        return null;
    }

    public static void AddComponentToAllChildren(
        Transform parent,
        Type component,
        bool includeParent = false
    )
    {
        if (includeParent)
        {
            parent.gameObject.AddComponent(component);
        }

        foreach (Transform child in parent)
        {
            child.gameObject.AddComponent(component);
            AddComponentToAllChildren(child, component);
        }
    }

    public static void GetAllChildrenRecursive(Transform parent, List<GameObject> list)
    {
        foreach (Transform child in parent)
        {
            list.Add(child.gameObject);
            GetAllChildrenRecursive(child, list);
        }
    }

    public static void DrawWireEllipsoid(
        Vector3 center,
        float dimX,
        float dimY,
        float dimZ,
        Color? color = null
    )
    {
        // Salva colore corrente
        Color oldColor = Gizmos.color;
        if (color.HasValue)
            Gizmos.color = color.Value;

        // Salva matrice corrente
        Matrix4x4 oldMatrix = Gizmos.matrix;

        // Imposta trasformazione
        Vector3 scale = new Vector3(dimX, dimY, dimZ);
        Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.identity, scale);

        // Disegna sfera unitaria (che diventerà ellissoide)
        Gizmos.DrawWireSphere(Vector3.zero, 1f);

        // Ripristina matrice e colore
        Gizmos.matrix = oldMatrix;
        Gizmos.color = oldColor;
    }

    public static void DrawWireCapsule(Vector3 p1, Vector3 p2, float radius)
    {
#if UNITY_EDITOR

        // Special case when both points are in the same position
        if (p1 == p2)
        {
            // DrawWireSphere works only in gizmo methods
            Gizmos.DrawWireSphere(p1, radius);
            return;
        }
        using (new UnityEditor.Handles.DrawingScope(Gizmos.color, Gizmos.matrix))
        {
            Quaternion p1Rotation = Quaternion.LookRotation(p1 - p2);
            Quaternion p2Rotation = Quaternion.LookRotation(p2 - p1);
            // Check if capsule direction is collinear to Vector.up
            float c = Vector3.Dot((p1 - p2).normalized, Vector3.up);
            if (c == 1f || c == -1f)
            {
                // Fix rotation
                p2Rotation = Quaternion.Euler(
                    p2Rotation.eulerAngles.x,
                    p2Rotation.eulerAngles.y + 180f,
                    p2Rotation.eulerAngles.z
                );
            }
            // First side
            UnityEditor.Handles.DrawWireArc(
                p1,
                p1Rotation * Vector3.left,
                p1Rotation * Vector3.down,
                180f,
                radius
            );
            UnityEditor.Handles.DrawWireArc(
                p1,
                p1Rotation * Vector3.up,
                p1Rotation * Vector3.left,
                180f,
                radius
            );
            UnityEditor.Handles.DrawWireDisc(p1, (p2 - p1).normalized, radius);
            // Second side
            UnityEditor.Handles.DrawWireArc(
                p2,
                p2Rotation * Vector3.left,
                p2Rotation * Vector3.down,
                180f,
                radius
            );
            UnityEditor.Handles.DrawWireArc(
                p2,
                p2Rotation * Vector3.up,
                p2Rotation * Vector3.left,
                180f,
                radius
            );
            UnityEditor.Handles.DrawWireDisc(p2, (p1 - p2).normalized, radius);
            // Lines
            UnityEditor.Handles.DrawLine(
                p1 + p1Rotation * Vector3.down * radius,
                p2 + p2Rotation * Vector3.down * radius
            );
            UnityEditor.Handles.DrawLine(
                p1 + p1Rotation * Vector3.left * radius,
                p2 + p2Rotation * Vector3.right * radius
            );
            UnityEditor.Handles.DrawLine(
                p1 + p1Rotation * Vector3.up * radius,
                p2 + p2Rotation * Vector3.up * radius
            );
            UnityEditor.Handles.DrawLine(
                p1 + p1Rotation * Vector3.right * radius,
                p2 + p2Rotation * Vector3.left * radius
            );
        }
#endif
    }

    /// <summary>
    /// Sets the layer of a transform and all its children recursively
    /// </summary>
    /// <param name="parent"></param>
    /// <param name="layer"></param>
    public static void SetLayerRecursively(Transform parent, int layer)
    {
        parent.gameObject.layer = layer;
        foreach (Transform child in parent)
        {
            SetLayerRecursively(child, layer);
        }
    }

    /// <summary>
    /// Gets all derived types of a given base type T
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static Type[] GetAllDerivedTypes<T>()
    {
        var baseType = typeof(T);
        var derivedTypes = new List<Type>();

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (var type in assembly.GetTypes())
            {
                if (baseType.IsAssignableFrom(type) && type != baseType && !type.IsAbstract)
                {
                    derivedTypes.Add(type);
                }
            }
        }

        return derivedTypes.ToArray();
    }

    public static Vector3 GetClosestPointsBetweenColliders(
        Collider col1,
        Collider col2,
        out Vector3 pointOnCol1,
        out Vector3 pointOnCol2,
        int iterations = 10
    )
    {
        // Inizia con una stima iniziale. Usare la posizione del transform è
        // spesso meglio di bounds.center, che è il centro dell'AABB.
        Vector3 guessOnCol2 = col2.transform.position;
        pointOnCol2 = guessOnCol2; // <-- QUESTA È LA RIGA DI CODICE MANCANTE

        for (int i = 0; i < iterations; i++)
        {
            // 1. Trova il punto su col1 più vicino alla nostra *ultima stima* di col2
            pointOnCol1 = col1.ClosestPoint(guessOnCol2);

            // 2. Usa quel nuovo punto su col1 per trovare il punto più vicino su col2
            pointOnCol2 = col2.ClosestPoint(pointOnCol1);

            // 3. Controlla se la stima è convergente (non si muove quasi più)
            // Se la nuova stima (pointOnCol2) è quasi uguale alla stima precedente (guessOnCol2),
            // abbiamo trovato la soluzione e possiamo fermarci in anticipo.
            if (Vector3.SqrMagnitude(pointOnCol2 - guessOnCol2) < 0.0001f)
            {
                break;
            }

            // 4. Prepara per la prossima iterazione
            guessOnCol2 = pointOnCol2;
        }

        // Per sicurezza, dopo il loop, rieseguiamo il calcolo di pointOnCol1
        // per assicurarci che corrisponda all'ultimo pointOnCol2.
        pointOnCol1 = col1.ClosestPoint(pointOnCol2);

        return pointOnCol2 - pointOnCol1;
    }

    public static void RemoveAllComponentsExcept<T>(GameObject obj)
        where T : Component
    {
        Component[] allComponents = obj.GetComponents<Component>();

        // 1. Rimuovi prima i componenti dipendenti (che hanno RequireComponent), tranne T
        foreach (var comp in allComponents)
        {
            if (comp is T || comp is Transform)
                continue;

            var attrs = comp.GetType().GetCustomAttributes(typeof(RequireComponent), true);
            if (attrs.Length > 0)
            {
                DestroyImmediate(comp);
            }
        }

        // 2. Poi rimuovi i componenti rimanenti senza dipendenze, tranne T
        foreach (var comp in obj.GetComponents<Component>())
        {
            if (comp != null && !(comp is T) && !(comp is Transform))
            {
                DestroyImmediate(comp);
            }
        }
    }

    public static GameObject CreateEmptyCopy(
        GameObject original,
        string newName,
        Transform parent = null
    )
    {
        // Crea un nuovo GameObject vuoto
        GameObject copy = new GameObject(newName);
        if (parent != null)
        {
            copy.transform.parent = parent;
        }

        // Copia posizione, rotazione e scala
        copy.transform.position = original.transform.position;
        copy.transform.rotation = original.transform.rotation;
        copy.transform.localScale = original.transform.localScale;

        // Se vuoi copiare anche la gerarchia dei figli senza componenti, ricorsivamente:
        foreach (Transform child in original.transform)
        {
            CreateEmptyCopy(child.gameObject, child.name, copy.transform);
        }

        return copy;
    }

    public static bool IsAParentRecursive(Transform parent, Transform child)
    {
        Transform current = child.parent;
        while (current != null)
        {
            if (current == parent)
                return true;
            current = current.parent;
        }
        return false;
    }

    public static Vector3 GetBoxColliderBottomWorldPoint(BoxCollider collider)
    {
        Transform t = collider.transform;
        Vector3 center = collider.center;
        Vector3 size = collider.size;
        Vector3[] points = new Vector3[8];
        int i = 0;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
            points[i++] = t.TransformPoint(center + Vector3.Scale(size / 2f, new Vector3(x, y, z)));

        Vector3 lowest = points[0];
        foreach (var p in points)
            if (p.y < lowest.y)
                lowest = p;
        return lowest;
    }

    public static List<string> GetAllPathsOfExtensionsInDirectory(
        string directoryPath,
        string[] extensions
    )
    {
        List<string> paths = new List<string>();
        string folderRel = "Assets" + directoryPath.Substring(Application.dataPath.Length);
        // Cerca tutti gli asset nella cartella e sottocartelle
        string[] guids = AssetDatabase.FindAssets("", new[] { folderRel });

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var ext in extensions)
            {
                if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                {
                    paths.Add(path);
                    break;
                }
            }
        }
        return paths;
    }

    public static void CallCoroutineAfterDelay(
        MonoBehaviour monoBehaviour,
        IEnumerator coroutine,
        float delaySeconds
    )
    {
        IEnumerator ICallCoroutineAfterDelay()
        {
            yield return new WaitForSeconds(delaySeconds);
            monoBehaviour.StartCoroutine(coroutine);
        }

        monoBehaviour.StartCoroutine(ICallCoroutineAfterDelay());
    }

    public static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    public static void AddCopyTransformRecursively(
        GameObject source,
        GameObject target,
        bool includeParent = false
    )
    {
        if (includeParent)
        {
            target.AddComponent<CopyObjectTransformPlay>().sourceTransform = source.transform;
        }

        for (int i = 0; i < source.transform.childCount; i++)
        {
            if (i >= target.transform.childCount)
                break;
            AddCopyTransformRecursively(
                source.transform.GetChild(i).gameObject,
                target.transform.GetChild(i).gameObject,
                true
            );
        }
    }
}
