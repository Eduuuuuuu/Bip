using UnityEngine;

public class WorldSpaceBillboard : MonoBehaviour
{
    [Header("Acompanhamento")]
    public Transform followTarget;
    public Vector3 followOffset;

    Camera targetCamera;

    void LateUpdate()
    {
        if (followTarget != null)
            transform.position = followTarget.TransformPoint(followOffset);

        if (targetCamera == null)
            targetCamera = Camera.main;
        if (targetCamera == null)
            return;

        Vector3 direction = transform.position - targetCamera.transform.position;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
