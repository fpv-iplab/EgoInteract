using UnityEngine;

public class HandCollider : MonoBehaviour
{
    HandCollisionManager handCollisionManager;
    bool isColliding = false;

    private void Awake()
    {
        handCollisionManager = GetComponentInParent<HandCollisionManager>();
        if (handCollisionManager == null)
        {
            Debug.LogError("FingerCollider must be a child of HandCollisionManager.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        isColliding = true;
        handCollisionManager.SetColliding(transform, true);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isColliding)
        {
            isColliding = true;
            handCollisionManager.SetColliding(transform, true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        isColliding = false;
        handCollisionManager.SetColliding(transform, false);
    }
}
