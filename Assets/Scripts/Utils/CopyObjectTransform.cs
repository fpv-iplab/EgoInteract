using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CopyObjectTransform))]
public class CopyObjectTransformEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector(); // Disegna l'Inspector standard

        if (GUILayout.Button("Initialize"))
        {
            // Codice eseguito al clic del bottone
            CopyObjectTransform script = (CopyObjectTransform)target;
            script.Init();
        }
    }
}

public class CopyObjectTransform : MonoBehaviour
{
    public GameObject reference;
    public List<GameObject> childrenTransforms;
    public List<GameObjectPair> pairs;

    public void Init()
    {
        childrenTransforms = new List<GameObject>();
        UtilsFunctions.GetAllChildrenRecursive(transform, childrenTransforms);

        pairs = new List<GameObjectPair>
        {
            new GameObjectPair { source = reference, target = gameObject },
        };

        foreach (var child in childrenTransforms)
        {
            Transform match = UtilsFunctions.FindDeepChild(reference.transform, child.name);
            if (match != null)
            {
                pairs.Add(new GameObjectPair { source = match.gameObject, target = child });
            }
        }
    }

    void OnDrawGizmos()
    {
        if (reference != null)
        {
            for (int i = 0; i < pairs.Count; i++)
            {
                pairs[i].target.transform.position = pairs[i].source.transform.position;
                pairs[i].target.transform.rotation = pairs[i].source.transform.rotation;
            }
        }
    }
}
