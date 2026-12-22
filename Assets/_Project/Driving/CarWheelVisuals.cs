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
        frontRest = System.Array.ConvertAll(front, wheel => wheel.localPosition);
        rearRest = System.Array.ConvertAll(rear, wheel => wheel.localPosition);
        controller = GetComponent<ArcadeCarController>();
    }

    void LateUpdate()
    {
        float speed = Vector3.Dot(body.linearVelocity, transform.forward);
        // The FBX faces local -Z. Positive road speed turns around local -X.
        roll = (roll - speed * Time.deltaTime * Mathf.Rad2Deg / radius) % 360f;
        steer = Mathf.MoveTowards(steer, controller.Steering, 140f * Time.deltaTime);
        Quaternion rotation = Quaternion.AngleAxis(roll, Vector3.right);
        Quaternion turn = Quaternion.AngleAxis(steer, Vector3.up);
        for (int i=0; i<front.Length; i++) Place(front[i], frontRest[i], turn * rotation);
        for (int i=0; i<rear.Length; i++) Place(rear[i], rearRest[i], rotation);
    }

    void Place(Transform wheel, Vector3 local, Quaternion rotation)
    {
        wheel.localRotation = rotation;

        // Never feed last frame's suspension travel into the next ray origin.
        Vector3 p = wheel.parent.TransformPoint(local);
        if (Physics.Raycast(p + Vector3.up*.4f, Vector3.down, out var hit, .86f, 1, QueryTriggerInteraction.Ignore))
            local.y += Mathf.Clamp(hit.point.y + radius + .009f - p.y, -.13f, .10f);
        wheel.localPosition = local;
    }
}
