using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class ArcadeCarController : MonoBehaviour
{
    [SerializeField] CarConfigSO config;
    [SerializeField] Transform[] suspensionPoints;
    [SerializeField] LayerMask ground = 1;
    Rigidbody body;
    Vector3 spawn;
    Quaternion heading;
    float throttle, steering;
    bool handbrake, nitro;
    float steerInput;
    const float ReferenceMass = 1480f;
    string defaultsJson;
    public event Action CarReset;
    public CarConfigSO Tune { get; private set; }
    public CarConfigSO BaseConfig => config;
    public LayerMask GroundMask => ground;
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
        if (config)
        {
            Tune = Instantiate(config);
        }
        else
        {
            Debug.LogWarning($"[{name}] CarConfigSO is not assigned. Using runtime defaults.", this);
            Tune = ScriptableObject.CreateInstance<CarConfigSO>();
        }
        defaultsJson = JsonUtility.ToJson(Tune);
        spawn = body.position;
        heading = body.rotation;
        RefillNitro();
        body.constraints = RigidbodyConstraints.None;
        ApplyMass();
    }

    void OnDestroy()
    {
        if (Tune) Destroy(Tune);
    }

    public void RestoreDefaults()
    {
        if (!Tune) return;
        JsonUtility.FromJsonOverwrite(defaultsJson, Tune);
        NitroRemaining = Mathf.Clamp(NitroRemaining, 0f, Mathf.Max(0f, Tune.nitroSeconds));
    }

    public void RefillNitro() => NitroRemaining = Tune ? Mathf.Max(0f, Tune.nitroSeconds) : 0f;

    void ApplyMass()
    {
        body.mass = Mathf.Max(1f, Tune.mass);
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
        RefillNitro();
        CarReset?.Invoke();
    }

    void FixedUpdate()
    {
        if (!Tune) return;
        var c = Tune;
        if (Mathf.Abs(body.mass - Mathf.Max(1f, c.mass)) > 0.01f ||
            Mathf.Abs(body.centerOfMass.y - c.centreHeight + .56f) > .001f)
            ApplyMass();

        int pointCount = 0;
        if (suspensionPoints != null)
        {
            for (int i = 0; i < suspensionPoints.Length; i++)
                if (suspensionPoints[i]) pointCount++;
        }
        if (pointCount == 0)
        {
            Contacts = 0;
            Slip = 0f;
            IsBoosting = false;
            return;
        }

        float dt = Time.fixedDeltaTime;
        Vector3 carUp = body.rotation * Vector3.up;
        Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        else forward.Normalize();

        float speed = Vector3.Dot(body.linearVelocity, forward);
        float abs = Mathf.Abs(speed);
        float ratio = speed / Mathf.Max(0.1f, c.speedSteer);
        float lockAngle = c.steeringLock / (1 + .65f * ratio * ratio);
        float angle = steerInput * lockAngle;
        steering = Mathf.MoveTowards(steering, angle,
            dt * c.steeringLock / Mathf.Max(.05f, c.steeringTime) * (steerInput == 0 ? 1.6f : 1f));

        bool braking = speed * throttle < -.2f;
        IsBraking = braking || handbrake || (throttle < 0 && speed >= 0);
        float capacitySeconds = Mathf.Max(0f, c.nitroSeconds);
        NitroRemaining = Mathf.Clamp(NitroRemaining, 0f, capacitySeconds);
        bool wantsBoost = nitro && throttle > 0 && !braking && !handbrake;
        float boostFraction = wantsBoost && Contacts >= 2 ? Mathf.Min(1f, NitroRemaining / dt) : 0f;
        float limit = (throttle < 0 ? c.reverseKph : c.maxSpeedKph * Mathf.Lerp(1f, c.nitroSpeedMultiplier, boostFraction)) / 3.6f;
        float power = c.acceleration * (1 - .38f * Mathf.Clamp01(abs / Mathf.Max(0.1f, limit)));
        float drive = throttle * (power + c.nitroAcceleration * boostFraction);
        if (braking || throttle == 0 || handbrake)
        {
            float decel = handbrake ? c.handbrakeDrag : braking ? c.brake : c.coast;
            drive = abs < 0.02f ? 0f : -Mathf.Sign(speed) * Mathf.Min(decel, abs / dt * body.mass / ReferenceMass);
        }
        else if (abs > limit && speed * throttle > 0)
            drive = -Mathf.Sign(speed) * Mathf.Min(3, (abs - limit) * 2);
        else drive *= Mathf.Clamp01((limit - abs) / 2);

        Contacts = 0;
        Slip = 0;
        // Set static sag independently of spring rate so tuning never sinks the wheels.
        float spring = Mathf.Max(1f, c.spring);
        float rest = c.restLength - .09f + body.mass * Physics.gravity.magnitude / (pointCount * spring);
        float frontCompression = 0, rearCompression = 0;
        int frontContacts = 0, rearContacts = 0;
        for (int i = 0; i < suspensionPoints.Length; i++)
        {
            Transform point = suspensionPoints[i];
            if (!point) continue;
            Vector3 p = body.position + body.rotation * point.localPosition;
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, rest,
                ground, QueryTriggerInteraction.Ignore)) continue;
            if (hit.rigidbody == body || hit.normal.y < .45f) continue;
            float compression = rest - hit.distance;
            float suspVel = body.GetPointVelocity(p).y;
            float load = Mathf.Clamp(compression * spring - suspVel * c.damper, 0, body.mass * 8f);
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
            float longitudinal = drive * ReferenceMass / pointCount;
            float lateral = -slip * body.mass * (front ? 3.8f : 4.5f) * (handbrake && !front ? .42f : 1);
            Vector3 tire = Vector3.ClampMagnitude(dir * longitudinal + right * lateral, capacity);
            body.AddForceAtPosition(tire, hit.point);
        }
        // Anti-roll bars couple the two wheels of each grounded axle.
        float roll = (frontContacts == 2 ? frontCompression : 0) + (rearContacts == 2 ? rearCompression : 0);
        body.AddTorque(body.rotation * Vector3.forward * roll * c.antiRoll, ForceMode.Acceleration);
        IsBoosting = boostFraction > 0f && Contacts > 0;
        if (IsBoosting)
        {
            NitroRemaining = Mathf.Max(0f, NitroRemaining - dt * boostFraction);
        }
        else if (!nitro && capacitySeconds > 0f && Contacts >= 2)
        {
            // Recharge only after releasing the boost button; a held button cannot pulse an empty tank.
            float driftBonus = Mathf.InverseLerp(2.2f, 12f, Slip) * c.nitroDriftRecharge;
            float cruiseRate = abs > 5f ? c.nitroCruiseRecharge : 0f;
            NitroRemaining = Mathf.Min(capacitySeconds, NitroRemaining + (cruiseRate + driftBonus) * dt);
        }
        if (Contacts > 0)
            body.AddTorque(Vector3.down * body.angularVelocity.y * c.yawDamping, ForceMode.Acceleration);

        if (Contacts > 0)
        {
            float recovery = Mathf.InverseLerp(.98f, .35f, carUp.y);
            body.AddTorque(Vector3.Cross(carUp, Vector3.up) * (12 + 30 * recovery)
                - Vector3.ProjectOnPlane(body.angularVelocity, Vector3.up) * 5, ForceMode.Acceleration);
        }
    }
}
