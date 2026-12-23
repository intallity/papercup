using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class TrafficVehicle : MonoBehaviour
{
    [SerializeField] Vector3[] waypoints;
    [SerializeField, Min(2)] float cruiseSpeed = 11;
    Rigidbody body;
    int next = 1;
    float speed;
    readonly RaycastHit[] obstacles = new RaycastHit[16];

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length < 3) return;
        float dt = Time.fixedDeltaTime;
        Vector3 position = body.position;
        Vector3 delta = waypoints[next] - position;
        delta.y = 0;
        if (delta.magnitude < 0.65f)
        {
            next = (next + 1) % waypoints.Length;
            delta = waypoints[next] - position;
            delta.y = 0;
        }
        if (delta.sqrMagnitude < 0.001f) return;
        Vector3 direction = delta.normalized;
        Quaternion desired = Quaternion.LookRotation(direction);
        float angle = Quaternion.Angle(body.rotation, desired);
        float targetSpeed = Mathf.Lerp(cruiseSpeed, 3.2f, Mathf.InverseLerp(6, 65, angle));
        float stoppingDistance = 1.8f + speed * 0.9f + speed * speed / 12;
        int count = Physics.SphereCastNonAlloc(position + Vector3.up * .55f + body.rotation * Vector3.forward * 2.45f,
            .75f, body.rotation * Vector3.forward, obstacles, stoppingDistance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (obstacles[i].rigidbody == body) continue;
            // Flat ground and curbs lie below the vehicle's forward probe.
            if (obstacles[i].normal.y > .7f) continue;
            targetSpeed = Mathf.Min(targetSpeed, Mathf.Max(0, (obstacles[i].distance - 1.4f) * .9f));
        }
        speed = Mathf.MoveTowards(speed, targetSpeed, dt * (targetSpeed < speed ? 8f : 2.1f));
        Quaternion rotation = Quaternion.RotateTowards(body.rotation, desired, 95f * dt);
        body.MoveRotation(rotation);
        // Follow the lane center closely even when taking a tight turn.
        body.MovePosition(position + direction * Mathf.Min(speed * dt, delta.magnitude));
    }
}
