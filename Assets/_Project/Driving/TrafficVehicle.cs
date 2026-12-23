using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class TrafficVehicle : MonoBehaviour
{
    [SerializeField] Vector3[] waypoints;
    [SerializeField, Min(2)] float cruiseSpeed = 11;
    [SerializeField] LayerMask obstacleMask = (1 << 0) | (1 << 2); // Default world + Ignore Raycast vehicles
    Rigidbody body;
    int next = 1;
    float speed;
    readonly RaycastHit[] obstacles = new RaycastHit[16];

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        if (waypoints != null && waypoints.Length > 0)
            next = Mathf.Clamp(next, 0, waypoints.Length - 1);
    }

    void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length < 3) return;
        float dt = Time.fixedDeltaTime;
        Vector3 position = body.position;
        Vector3 delta = waypoints[next] - position;
        delta.y = 0;
        if (delta.magnitude < 0.9f)
        {
            next = (next + 1) % waypoints.Length;
            delta = waypoints[next] - position;
            delta.y = 0;
        }
        if (delta.sqrMagnitude < 0.001f) return;

        Vector3 direction = delta.normalized;
        Quaternion desired = Quaternion.LookRotation(direction);
        float angle = Quaternion.Angle(body.rotation, desired);
        float targetSpeed = Mathf.Lerp(cruiseSpeed, 3.0f, Mathf.InverseLerp(8f, 65f, angle));
        float stoppingDistance = 1.8f + speed * 0.9f + speed * speed / 12f;
        Vector3 forward = body.rotation * Vector3.forward;
        int count = Physics.SphereCastNonAlloc(position + Vector3.up * .85f + forward * 2.45f,
            .65f, forward, obstacles, stoppingDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = obstacles[i];
            if (hit.rigidbody == body) continue;
            // Flat ground and curbs lie below the vehicle's forward probe.
            if (hit.normal.y > .7f) continue;
            targetSpeed = Mathf.Min(targetSpeed, Mathf.Max(0, (hit.distance - 1.4f) * .9f));
        }

        speed = Mathf.MoveTowards(speed, targetSpeed, dt * (targetSpeed < speed ? 8f : 2.1f));
        Quaternion rotation = Quaternion.RotateTowards(body.rotation, desired, 125f * dt);
        body.MoveRotation(rotation);

        // Move along actual heading instead of sliding sideways toward the waypoint.
        // Blend slightly toward lane center on very tight corners so cars stay on narrow streets.
        Vector3 heading = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
        Vector3 moveDir = angle > 40f ? Vector3.Slerp(heading, direction, 0.2f).normalized : heading;
        body.MovePosition(position + moveDir * Mathf.Min(speed * dt, delta.magnitude));
    }
}
