using UnityEngine;

public class SimpleHandGenerator : MonoBehaviour
{
    public float sphereRadius = 0.05f;
    public float fingerLength = 0.1f;
    public float palmSize = 0.2f;

    void Start()
    {
        // Creazione del palmo della mano (una sfera più grande)
        CreatePalm();

        // Creazione delle dita
        CreateFingers();
    }

    void CreatePalm()
    {
        GameObject palm = CreateSphere(transform.position, palmSize);
        palm.name = "Palm";
    }

    void CreateFingers()
    {
        Vector3[] fingerPositions =
        {
            new Vector3(-0.05f, 0.1f, 0), // Posizione base del pollice
            new Vector3(0.05f, 0.1f, 0), // Posizione base dell'indice
            new Vector3(0.1f, 0.05f, 0), // Posizione base del medio
            new Vector3(0.1f, -0.05f, 0), // Posizione base dell'anulare
            new Vector3(0.05f, -0.1f, 0), // Posizione base del mignolo
        };

        // Creazione delle dita (sfere per ogni falange)
        for (int i = 0; i < fingerPositions.Length; i++)
        {
            Vector3 basePosition = fingerPositions[i];
            CreateFinger(basePosition);
        }
    }

    void CreateFinger(Vector3 basePosition)
    {
        // Creazione della sfera per la base della falange
        GameObject fingerBase = CreateSphere(transform.position + basePosition, sphereRadius);
        fingerBase.name = "FingerBase";

        // Creazione delle falangi superiori (sfera per ogni segmento)
        for (int i = 0; i < 2; i++) // 2 falangi per dito
        {
            CreateSphere(
                fingerBase.transform.position + Vector3.up * fingerLength * (i + 1),
                sphereRadius
            );
        }
    }

    GameObject CreateSphere(Vector3 position, float radius)
    {
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.position = position;
        sphere.transform.localScale = new Vector3(radius, radius, radius);
        return sphere;
    }
}
