using UnityEngine;

[RequireComponent(typeof(ArcadeCarController), typeof(Rigidbody))]
public sealed class CarWheelVisuals : MonoBehaviour
{
    [SerializeField] Transform[] front;
    [SerializeField] Transform[] rear;
    [SerializeField, Min(.01f)] float radius = .344f;

    Vector3[] frontRest, rearRest;
    Rigidbody body;
    ArcadeCarController controller;
    float roll;
    float steer;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        controller = GetComponent<ArcadeCarController>();
        front = front ?? System.Array.Empty<Transform>();
        rear = rear ?? System.Array.Empty<Transform>();
        frontRest = System.Array.ConvertAll(front, wheel => wheel ? wheel.localPosition : Vector3.zero);
        rearRest = System.Array.ConvertAll(rear, wheel => wheel ? wheel.localPosition : Vector3.zero);
    }

    void LateUpdate()
    {
        if (!body || !controller) return;
        float speed = Vector3.Dot(body.linearVelocity, transform.forward);
        // Current FBX meshes face local -Z, so positive road speed turns around local -X.
        roll = (roll - speed * Time.deltaTime * Mathf.Rad2Deg / radius) % 360f;
        steer = Mathf.MoveTowards(steer, controller.Steering, 140f * Time.deltaTime);
        Quaternion rotation = Quaternion.AngleAxis(roll, Vector3.right);
        Quaternion turn = Quaternion.AngleAxis(steer, Vector3.up);
        LayerMask groundMask = controller.GroundMask;
        for (int i = 0; i < front.Length; i++)
            if (front[i]) Place(front[i], frontRest[i], turn * rotation, groundMask);
        for (int i = 0; i < rear.Length; i++)
            if (rear[i]) Place(rear[i], rearRest[i], rotation, groundMask);
    }

    void Place(Transform wheel, Vector3 local, Quaternion rotation, LayerMask groundMask)
    {
        wheel.localRotation = rotation;
        if (!wheel.parent) return;

        // Never feed last frame's suspension travel into the next ray origin.
        Vector3 p = wheel.parent.TransformPoint(local);
        if (Physics.Raycast(p + Vector3.up * .4f, Vector3.down, out var hit, .86f, groundMask, QueryTriggerInteraction.Ignore))
            local.y += Mathf.Clamp(hit.point.y + radius + .009f - p.y, -.13f, .10f);
        wheel.localPosition = local;
    }
}
