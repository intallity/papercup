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
    public float NitroRemaining { get; private set; }
    public bool IsBraking { get; private set; }
    public bool IsBoosting { get; private set; }
    public float NitroFraction => config.nitroSeconds > 0 ? Mathf.Clamp01(NitroRemaining / config.nitroSeconds) : 0;
    public float SpeedKph => body ? Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude * 3.6f : 0;
    public float Steering => steering;
    public int Contacts { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        spawn = body.position;
        heading = body.rotation;
        NitroRemaining = config.nitroSeconds;
    }

    public void SetInput(float drive, float turn, bool slide, bool boost)
    {
        throttle = Mathf.Clamp(drive, -1, 1);
        steering = Mathf.Clamp(turn, -1, 1);
        handbrake = slide;
        nitro = boost;
    }

    public void ResetCar()
    {
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        IsBraking = false;
        IsBoosting = false;
        body.position = spawn;
        body.rotation = heading;
        NitroRemaining = config.nitroSeconds;
    }

    void FixedUpdate()
    {
        IsBraking = false;
        IsBoosting = false;
        Contacts = 0;
        foreach (Transform point in suspensionPoints)
        {
            Vector3 p = body.position + body.rotation * point.localPosition;
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit hit, config.restLength,
                    ground, QueryTriggerInteraction.Ignore)) continue;

            float load = (config.restLength - hit.distance) * config.spring
                       - body.GetPointVelocity(p).y * config.damper;
            body.AddForceAtPosition(Vector3.up * Mathf.Max(0, load), p);
            Contacts++;
        }
        if (Contacts < 2) return;

        float dt = Time.fixedDeltaTime;
        Vector3 forward = body.rotation * Vector3.forward;
        Vector3 right = body.rotation * Vector3.right;
        Vector3 v = body.linearVelocity;
        float speed = Vector3.Dot(v, forward);
        float side = Vector3.Dot(v, right);
        bool braking = speed * throttle < 0;
        IsBraking = braking || handbrake || (throttle < 0 && speed >= 0);
        bool boost = nitro && throttle > 0 && !braking && !handbrake && NitroRemaining > 0;
        IsBoosting = boost;
        if (boost) NitroRemaining = Mathf.Max(0, NitroRemaining - dt);

        float limit = config.maxSpeedKph / 3.6f * (boost ? config.nitroSpeedMultiplier : 1);
        float target = throttle < 0 ? throttle * config.reverseKph / 3.6f : throttle * limit;
        float rate = braking ? config.brake : throttle == 0 ? config.coast :
            config.acceleration + (boost ? config.nitroAcceleration : 0);
        speed = Mathf.MoveTowards(speed, braking ? 0 : target, rate * dt);
        if (handbrake) speed = Mathf.MoveTowards(speed, 0, config.handbrakeDrag * dt);

        float grip = config.grip * (handbrake ? 1 - config.handbrakeSlip : 1);
        side *= Mathf.Exp(-grip * dt);
        body.linearVelocity = forward * speed + right * side + Vector3.up * v.y;

        float yaw = steering * config.turnDegreesPerSecond * Mathf.Clamp(speed / 7, -1, 1)
                  / (1 + Mathf.Abs(speed) / 35);
        body.angularVelocity = Vector3.up * (yaw * Mathf.Deg2Rad);
    }
}
