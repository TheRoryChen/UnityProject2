using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;      // player
    public float smoothTime = 0.15f;
    public Vector2 minPos;        // optional: level left/bottom limit
    public Vector2 maxPos;        // optional: level right/top limit
    public bool useLimits = false;

    Vector3 velocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        // desired camera position (follow player)
        Vector3 targetPos = new Vector3(target.position.x, target.position.y, transform.position.z);

        // smooth follow
        Vector3 newPos = Vector3.SmoothDamp(transform.position, targetPos, ref velocity, smoothTime);

        // clamp to level bounds if enabled
        if (useLimits)
        {
            newPos.x = Mathf.Clamp(newPos.x, minPos.x, maxPos.x);
            newPos.y = Mathf.Clamp(newPos.y, minPos.y, maxPos.y);
        }

        transform.position = newPos;
    }
}
