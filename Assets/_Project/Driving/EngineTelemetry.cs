using UnityEngine;

// Shared presentation model for the automatic gearbox, sound and dashboard.
[DefaultExecutionOrder(-20)]
[RequireComponent(typeof(ArcadeCarController))]
public sealed class EngineTelemetry : MonoBehaviour
{
    [SerializeField] float[] upshiftKph = { 53, 89, 128, 169, 225 };
    ArcadeCarController car;
    Rigidbody body;
    int index;
    float shift;
    public int Gear { get; private set; }
    public float Rpm { get; private set; } = 850;
    public float Load { get; private set; }

    void Awake()
    {
        car = GetComponent<ArcadeCarController>();
        body = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (!car || !body || upshiftKph == null || upshiftKph.Length == 0) return;
        float speed = car.SpeedKph;
        bool reverse = Vector3.Dot(body.linearVelocity, transform.forward) < -.3f;
        if (reverse || speed < 1) { index = 0; shift = 0; }
        else if (index < upshiftKph.Length - 1 && speed >= upshiftKph[index])
        {
            index++;
            shift = .14f;
        }
        else if (index > 0 && speed < upshiftKph[index - 1] * .73f) index--;

        Gear = reverse ? -1 : speed < 1 && car.Drive == 0 ? 0 : index + 1;
        shift = Mathf.Max(0, shift - Time.deltaTime);
        float demand = shift > 0 ? 0 : car.Drive;
        Load = Mathf.MoveTowards(Load, demand, Time.deltaTime * 8);
        float wheelspinBoost = car.Contacts >= 2 && demand > 0.2f ? Mathf.Clamp(car.Slip * 120f, 0f, 1100f) : 0f;
        float topKph = Mathf.Max(1f, upshiftKph[Mathf.Clamp(index, 0, upshiftKph.Length - 1)]);
        float target = Mathf.Max(850 + 1550 * Load, 7700 * speed / topKph + wheelspinBoost);
        Rpm = Mathf.Lerp(Rpm, Mathf.Min(8400, target), 1 - Mathf.Exp(-Time.deltaTime * 12));
    }
}
