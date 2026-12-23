using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class ArcadeCarController : MonoBehaviour
{
    [SerializeField] CarConfigSO config;
    [SerializeField] Transform[] suspensionPoints;
    [SerializeField] LayerMask ground;
    Rigidbody body;
    Vector3 spawn;
    Quaternion heading;
    float throttle, steering;
    bool handbrake, nitro;
    const float ReferenceMass = 1480f;
    float steerInput;
    public CarConfigSO Tune { get; private set; }
    public float NitroRemaining { get; private set; }
    public bool IsBraking { get; private set; }
    public bool IsBoosting { get; private set; }
    public float NitroFraction => Tune && Tune.nitroSeconds > 0 ? Mathf.Clamp01(NitroRemaining / Tune.nitroSeconds) : 0;
    public float SpeedKph => body ? Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude * 3.6f : 0;
    public float Steering => steering;
    public float Drive => IsBraking ? 0 : Mathf.Abs(throttle);
    public float Slip { get; private set; }
    public int Contacts { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        Tune = Instantiate(config);
        spawn = body.position;
        heading = body.rotation;
        NitroRemaining = Tune.nitroSeconds;
        body.constraints = RigidbodyConstraints.None;
        ApplyMass();
    }

    void OnDestroy()
    {
        if (Tune) Destroy(Tune);
    }

    public void RestoreDefaults() => JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(config), Tune);

    void ApplyMass()
    {
        body.mass = Tune.mass;
        body.centerOfMass = Vector3.up * (Tune.centreHeight - .56f);
        body.ResetInertiaTensor();
        body.WakeUp();
    }

    public void SetInput(float drive, float turn, bool slide, bool boost)
    {
        throttle = Mathf.Clamp(drive, -1, 1);
        steerInput = Mathf.Clamp(turn, -1, 1);
        handbrake = slide;
        nitro = boost;
    }

    public void ResetCar()
    {
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        IsBraking = IsBoosting = false;
        Slip = steering = 0;
        body.position = spawn;
        body.rotation = heading;
        NitroRemaining = Tune.nitroSeconds;
    }

    void FixedUpdate()
    {
        var c = Tune;
        if (body.mass != c.mass || Mathf.Abs(body.centerOfMass.y - c.centreHeight + .56f) > .001f)
            ApplyMass();

        float dt = Time.fixedDeltaTime;
        Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, Vector3.up).normalized;
        float speed = Vector3.Dot(body.linearVelocity, forward);
        float abs = Mathf.Abs(speed);
        float ratio = speed / c.speedSteer;
        float lockAngle = c.steeringLock / (1 + .65f * ratio * ratio);
        float angle = steerInput * lockAngle;
        steering = Mathf.MoveTowards(steering, angle,
            dt * c.steeringLock / Mathf.Max(.05f, c.steeringTime) * (steerInput == 0 ? 1.6f : 1f));

        bool braking = speed * throttle < -.2f;
        IsBraking = braking || handbrake || (throttle < 0 && speed >= 0);
        bool boost = nitro && throttle > 0 && !braking && !handbrake && NitroRemaining > 0;
        float limit = (throttle < 0 ? c.reverseKph : c.maxSpeedKph * (boost ? c.nitroSpeedMultiplier : 1)) / 3.6f;
        float power = c.acceleration * (1 - .38f * Mathf.Clamp01(abs / limit));
        float drive = throttle * (power + (boost ? c.nitroAcceleration : 0));
        if (braking || throttle == 0 || handbrake)
        {
            float decel = handbrake ? c.handbrakeDrag : braking ? c.brake : c.coast;
            drive = -Mathf.Sign(speed) * Mathf.Min(decel, abs / dt * c.mass / ReferenceMass);
        }
        else if (abs > limit && speed * throttle > 0)
            drive = -Mathf.Sign(speed) * Mathf.Min(3, (abs - limit) * 2);
        else drive *= Mathf.Clamp01((limit - abs) / 2);

        Contacts = 0;
        Slip = 0;
        // Set static sag independently of spring rate so tuning never sinks the wheels.
        float rest = c.restLength - .09f + body.mass * Physics.gravity.magnitude / (4 * c.spring);
        float frontCompression = 0, rearCompression = 0;
        int frontContacts = 0, rearContacts = 0;
        foreach (Transform point in suspensionPoints)
        {
            Vector3 p = body.position + body.rotation * point.localPosition;
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, rest,
                ground, QueryTriggerInteraction.Ignore)) continue;
            if (hit.rigidbody == body || hit.normal.y < .45f) continue;
            float compression = rest - hit.distance;
            float load = Mathf.Clamp(compression * c.spring - body.GetPointVelocity(p).y * c.damper, 0, body.mass * 8f);
            body.AddForceAtPosition(Vector3.up * load, p);
            Contacts++;
            bool front = point.localPosition.z > 0;
            float side = Mathf.Sign(point.localPosition.x);
            if (front) { frontCompression += compression * side; frontContacts++; }
            else { rearCompression += compression * side; rearContacts++; }
            Vector3 dir = front ? Quaternion.AngleAxis(steering, Vector3.up) * forward : forward;
            Vector3 right = Vector3.Cross(hit.normal, dir).normalized;
            dir = Vector3.Cross(right, hit.normal);
            float slip = Vector3.Dot(body.GetPointVelocity(hit.point), right);
            if (!front) Slip = Mathf.Max(Slip, Mathf.Abs(slip));
            float grip = front ? c.frontGrip : c.rearGrip * (handbrake ? 1 - c.handbrakeSlip : 1);
            // Load sensitivity limits the effect of sudden weight transfer.
            float capacity = Mathf.Min(load, body.mass * 3.8f) * grip;
            float longitudinal = drive * ReferenceMass * .25f;
            float lateral = -slip * body.mass * (front ? 3.8f : 4.5f) * (handbrake && !front ? .42f : 1);
            Vector3 tire = Vector3.ClampMagnitude(dir * longitudinal + right * lateral, capacity);
            body.AddForceAtPosition(tire, hit.point);
        }
        // Anti-roll bars couple the two wheels of each grounded axle.
        float roll = (frontContacts == 2 ? frontCompression : 0) + (rearContacts == 2 ? rearCompression : 0);
        body.AddTorque(body.rotation * Vector3.forward * roll * c.antiRoll, ForceMode.Acceleration);
        IsBoosting = boost && Contacts >= 2;
        if (IsBoosting) NitroRemaining = Mathf.Max(0, NitroRemaining - dt);
        if (Contacts > 0)
            body.AddTorque(Vector3.down * body.angularVelocity.y * c.yawDamping, ForceMode.Acceleration);

        Vector3 up = body.rotation * Vector3.up;
        if (Contacts > 0)
        {
            float recovery = Mathf.InverseLerp(.98f, .35f, up.y);
            body.AddTorque(Vector3.Cross(up, Vector3.up) * (12 + 30 * recovery)
                - Vector3.ProjectOnPlane(body.angularVelocity, Vector3.up) * 5, ForceMode.Acceleration);
        }
    }
}
