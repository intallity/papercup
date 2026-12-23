using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CarCamera : MonoBehaviour
{
    [SerializeField] ArcadeCarController target;
    [SerializeField] CameraConfigSO config;
    [SerializeField] LayerMask obstacleMask = (1 << 0) | (1 << 2);
    [SerializeField, Min(0.05f)] float collisionRadius = 0.28f;
    readonly RaycastHit[] cameraHits = new RaycastHit[32];

    Camera lens;
    Rigidbody targetBody;
    ArcadeCarController subscribedTarget;
    Quaternion heading;
    float smoothedEyeY;
    float smoothedFocusY;
    float smoothedLateral;
    Vector3 previousPos;
    float previousSpeedKph;
    float launch;
    float currentPullback;
    float currentRoll;
    float currentPitch;
    float currentFov;
    float shakeSeed;
    bool initialized;

    // Fallback values if config asset is not yet assigned.
    float Distance => config ? config.distance : 6.2f;
    float Height => config ? config.height : 2.15f;
    float LookAhead => config ? config.lookAhead : 5.4f;
    float FocusHeight => config ? config.focusHeight : 0.42f;
    float LaunchSpeedKph => config ? config.launchSpeedKph : 43f;
    float TurnResponse => config ? config.turnResponse : 7.2f;
    float VelocityFollow => config ? config.velocityFollow : 0.55f;
    float FollowSharpness => config ? config.followSharpness : 14f;
    float VerticalSharpness => config ? config.verticalSharpness : 10f;
    float AccelPullback => config ? config.accelPullback : 0.55f;
    float BoostPullback => config ? config.boostPullback : 0.85f;
    float BrakePushIn => config ? config.brakePushIn : 0.35f;
    float BaseFov => config ? config.baseFov : 59f;
    float IntroFovDrop => config ? config.introFovDrop : 5.5f;
    float SpeedFovGain => config ? config.speedFovGain : 10f;
    float BoostFovGain => config ? config.boostFovGain : 10.5f;
    float BrakeFovDrop => config ? config.brakeFovDrop : 2.2f;
    float MaxFov => config ? config.maxFov : 86f;
    float FovResponse => config ? config.fovResponse : 6f;
    float MaxRoll => config ? config.maxRollDegrees : 3.2f;
    float SteerRollGain => config ? config.steerRollGain : 0.085f;
    float SlipRollGain => config ? config.slipRollGain : 0.28f;
    float MaxPitch => config ? config.maxPitchDegrees : 2.2f;
    float TiltResponse => config ? config.tiltResponse : 7f;
    float SpeedShake => config ? config.speedShake : 0.022f;
    float BoostShake => config ? config.boostShake : 0.042f;
    float SlipShake => config ? config.slipShake : 0.028f;
    float AngularShake => config ? config.angularShakeDegrees : 0.48f;
    float ShakeFrequency => config ? config.shakeFrequency : 21f;

    void OnEnable()
    {
        lens = GetComponent<Camera>();
        shakeSeed = Random.Range(0f, 100f);
        CacheTargetBody();
        SubscribeTarget();
        if (target) Snap();
    }

    void OnDisable()
    {
        UnsubscribeTarget();
    }

    void SubscribeTarget()
    {
        if (subscribedTarget == target) return;
        UnsubscribeTarget();
        CacheTargetBody();
        if (target)
        {
            target.CarReset += Snap;
            subscribedTarget = target;
        }
    }

    void UnsubscribeTarget()
    {
        if (!subscribedTarget) return;
        subscribedTarget.CarReset -= Snap;
        subscribedTarget = null;
    }

    void CacheTargetBody()
    {
        targetBody = target ? target.GetComponent<Rigidbody>() : null;
    }

    public void Snap()
    {
        if (!target) return;
        if (!lens) lens = GetComponent<Camera>();
        launch = 0f;
        currentPullback = 0f;
        smoothedLateral = 0f;
        currentRoll = 0f;
        currentPitch = 0f;
        previousSpeedKph = target.SpeedKph;
        previousPos = target.transform.position;
        heading = Quaternion.Euler(0f, target.transform.eulerAngles.y, 0f);
        currentFov = Mathf.Clamp(BaseFov - IntroFovDrop, 35f, MaxFov);
        if (lens) lens.fieldOfView = currentFov;

        Vector3 offset = new Vector3(-1.48f, Height - 1.24f, -Distance + 1.1f);
        Vector3 eye = ResolveCollision(previousPos + Vector3.up * 0.85f, previousPos + heading * offset);
        Vector3 focus = previousPos + heading * new Vector3(0f, FocusHeight - 0.17f, LookAhead - 4.85f);
        smoothedEyeY = eye.y;
        smoothedFocusY = focus.y;
        transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
        initialized = true;
    }

    Vector3 ResolveCollision(Vector3 pivot, Vector3 desiredEye)
    {
        if (obstacleMask.value == 0) return desiredEye;
        Vector3 delta = desiredEye - pivot;
        float dist = delta.magnitude;
        if (dist <= 0.01f) return desiredEye;
        Vector3 dir = delta / dist;
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir, cameraHits, dist,
            obstacleMask, QueryTriggerInteraction.Ignore);
        RaycastHit[] hits = cameraHits;
        if (count == cameraHits.Length)
        {
            hits = Physics.SphereCastAll(pivot, collisionRadius, dir, dist, obstacleMask, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }
        float safeDist = dist;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (!hit.collider || hit.collider.transform.IsChildOf(target.transform)) continue;
            safeDist = Mathf.Min(safeDist, Mathf.Max(0f, hit.distance - .12f));
        }
        return pivot + dir * safeDist;
    }

    void LateUpdate()
    {
        if (!target) return;
        if (!lens) lens = GetComponent<Camera>();
        if (!targetBody) CacheTargetBody();
        if (subscribedTarget != target) SubscribeTarget();
        if (!initialized) Snap();

        float dt = Time.deltaTime;
        if (dt <= 0.00001f) return;

        Vector3 carPos = target.transform.position;
        float speedKph = target.SpeedKph;
        float jumpSqr = (carPos - previousPos).sqrMagnitude;
        bool likelyReset = jumpSqr > 100f || (jumpSqr > 0.25f && previousSpeedKph > 15f && speedKph < 1f);
        if (likelyReset)
        {
            Snap();
            return;
        }

        float accelKphPerSec = (speedKph - previousSpeedKph) / dt;
        previousPos = carPos;
        previousSpeedKph = speedKph;

        float speedNorm = Mathf.InverseLerp(18f, 210f, speedKph);
        float curvedSpeed = speedNorm * speedNorm * 0.65f + speedNorm * 0.35f;

        // Blend chase yaw between car heading and velocity direction so slides frame the exit.
        Vector3 flatForward = Vector3.ProjectOnPlane(target.transform.forward, Vector3.up);
        float targetYaw = flatForward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(flatForward.normalized, Vector3.up).eulerAngles.y
            : target.transform.eulerAngles.y;

        Vector3 flatVel = targetBody ? Vector3.ProjectOnPlane(targetBody.linearVelocity, Vector3.up) : flatForward * (speedKph / 3.6f);
        float signedSlip = 0f;
        if (flatVel.sqrMagnitude > 9f && flatForward.sqrMagnitude > 0.001f)
        {
            Vector3 velDir = flatVel.normalized;
            Vector3 fwdDir = flatForward.normalized;
            float forwardDot = Vector3.Dot(fwdDir, velDir);
            if (forwardDot > 0.1f)
            {
                float velYaw = Quaternion.LookRotation(velDir, Vector3.up).eulerAngles.y;
                float driftBlend = VelocityFollow * Mathf.InverseLerp(12f, 55f, speedKph);
                targetYaw = Mathf.LerpAngle(targetYaw, velYaw, driftBlend);
            }
            signedSlip = Vector3.Dot(flatVel, Vector3.Cross(Vector3.up, fwdDir));
        }

        float yawAlpha = 1f - Mathf.Exp(-TurnResponse * dt);
        heading = Quaternion.Slerp(heading, Quaternion.Euler(0f, targetYaw, 0f), yawAlpha);

        // Smooth one-shot transition from low rear-quarter launch angle into chase view.
        launch = Mathf.Max(launch, Mathf.Clamp01(speedKph / Mathf.Max(1f, LaunchSpeedKph)));
        float intro = 1f - Mathf.SmoothStep(0f, 1f, launch);

        // Dynamic pullback: breathe back on acceleration/nitro, tuck in slightly under braking.
        float accelNorm = Mathf.Clamp(accelKphPerSec / 35f, -1.2f, 1.4f);
        float targetPullback = target.IsBoosting
            ? BoostPullback + Mathf.Max(0f, accelNorm) * AccelPullback * 0.45f
            : target.IsBraking
                ? -BrakePushIn * Mathf.Clamp01(speedKph / 40f)
                : Mathf.Max(0f, accelNorm) * AccelPullback;
        float pullbackRate = target.IsBoosting ? 6.5f : 3.8f;
        currentPullback = Mathf.Lerp(currentPullback, targetPullback, 1f - Mathf.Exp(-pullbackRate * dt));

        // Dynamic FOV with faster kick on boost and softer release.
        float targetFov = BaseFov
            - IntroFovDrop * intro
            + SpeedFovGain * curvedSpeed
            + (target.IsBoosting ? BoostFovGain : 0f)
            - (target.IsBraking ? BrakeFovDrop * Mathf.Clamp01(speedKph / 50f) : 0f);
        targetFov = Mathf.Clamp(targetFov, 35f, MaxFov);
        float fovRate = target.IsBoosting ? FovResponse * 1.45f : FovResponse;
        currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-fovRate * dt));
        if (lens) lens.fieldOfView = currentFov;

        // Keep chase distance speed-independent: smooth local offsets and world Y only.
        float targetLateral = Mathf.Clamp(-signedSlip * 0.08f, -0.55f, 0.55f) * (1f - intro);
        smoothedLateral = Mathf.Lerp(smoothedLateral, targetLateral, 1f - Mathf.Exp(-FollowSharpness * 0.55f * dt));

        float sideOffset = -1.48f * intro + smoothedLateral;
        float desiredHeight = Height - 1.24f * intro + 0.08f * speedNorm * (1f - intro);
        float desiredDist = -Distance + 1.1f * intro - currentPullback * (1f - intro);
        Vector3 eyeCandidate = carPos + heading * new Vector3(sideOffset, desiredHeight, desiredDist);
        Vector3 focus = carPos + heading * new Vector3(
            smoothedLateral * 0.35f,
            FocusHeight - 0.17f * intro,
            LookAhead - 4.85f * intro + currentPullback * 0.35f * (1f - intro));

        float vertAlpha = 1f - Mathf.Exp(-VerticalSharpness * dt);
        smoothedEyeY = Mathf.Lerp(smoothedEyeY, eyeCandidate.y, vertAlpha);
        smoothedFocusY = Mathf.Lerp(smoothedFocusY, focus.y, vertAlpha);
        eyeCandidate.y = smoothedEyeY;
        focus.y = smoothedFocusY;

        // Subtle roll into corners/drift (including high-speed lateral G) and pitch nod under accel/brake.
        float steerFactor = target.Steering * Mathf.Clamp01(speedKph / 35f);
        float lateralG = targetBody ? targetBody.angularVelocity.y * (speedKph / 3.6f) : 0f;
        float targetRoll = Mathf.Clamp(
            steerFactor * SteerRollGain + lateralG * 0.075f - signedSlip * SlipRollGain,
            -MaxRoll,
            MaxRoll) * (1f - intro * 0.8f);
        float targetPitch = Mathf.Clamp(
            (target.IsBoosting ? -0.9f : 0f) - accelNorm * 0.7f,
            -MaxPitch,
            MaxPitch) * (1f - intro * 0.7f);
        float tiltAlpha = 1f - Mathf.Exp(-TiltResponse * dt);
        currentRoll = Mathf.Lerp(currentRoll, targetRoll, tiltAlpha);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, tiltAlpha);

        // Layered micro-shake: smooth high-speed tremor + sharper boost and slip rumble.
        float speedShakeAmt = SpeedShake * Mathf.InverseLerp(95f, 210f, speedKph);
        float boostShakeAmt = target.IsBoosting ? BoostShake : 0f;
        float slipShakeAmt = SlipShake * Mathf.Clamp01((target.Slip - 2f) / 10f);
        float totalShake = (speedShakeAmt + boostShakeAmt + slipShakeAmt) * (1f - intro * 0.6f);

        float t = Time.time * ShakeFrequency + shakeSeed;
        float nx = (Mathf.PerlinNoise(t, 3.1f) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(7.4f, t) - 0.5f) * 2f;
        float nr = (Mathf.PerlinNoise(t * 1.35f, 11.7f) - 0.5f) * 2f;
        Vector3 shakeOffset = heading * new Vector3(nx * totalShake, ny * totalShake * 0.75f, 0f);

        float shakeRatio = (SpeedShake + BoostShake + SlipShake) > 0.0001f
            ? Mathf.Clamp01(totalShake / (SpeedShake + BoostShake + SlipShake))
            : 0f;

        Vector3 eye = ResolveCollision(carPos + Vector3.up * 0.85f, eyeCandidate + shakeOffset);
        Quaternion look = Quaternion.LookRotation(focus - eye, Vector3.up);
        Quaternion tilt = Quaternion.Euler(currentPitch + ny * AngularShake * 0.35f * shakeRatio, 0f, currentRoll + nr * AngularShake * shakeRatio);
        transform.SetPositionAndRotation(eye, look * tilt);
    }
}
