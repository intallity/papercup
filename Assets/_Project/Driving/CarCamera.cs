using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CarCamera : MonoBehaviour
{
    [SerializeField] ArcadeCarController target;
    [SerializeField] float distance = 6.35f;
    [SerializeField] float height = 2.26f;
    [SerializeField] float turnResponse = 7.5f;
    [SerializeField] float baseFov = 59f;
    [SerializeField] float boostFov = 11f;
    [SerializeField] float vibration = .026f;
    Camera lens;
    Quaternion heading;
    Vector3 previous;
    float launch;

    void OnEnable()
    {
        lens = GetComponent<Camera>();
        if (target) Snap();
    }

    void Snap()
    {
        launch = 0;
        heading = Quaternion.Euler(0, target.transform.eulerAngles.y, 0);
        previous = target.transform.position;
        lens.fieldOfView = baseFov;
    }

    void LateUpdate()
    {
        Vector3 p = target.transform.position;
        if ((p - previous).sqrMagnitude > 100) Snap();
        previous = p;
        float speed = Mathf.InverseLerp(20, 200, target.SpeedKph);
        float dt = Time.deltaTime;
        heading = Quaternion.Slerp(heading, Quaternion.Euler(0, target.transform.eulerAngles.y, 0), 1 - Mathf.Exp(-turnResponse * dt));
        launch = Mathf.Max(launch, Mathf.Clamp01(target.SpeedKph / 43));
        float intro = 1 - Mathf.SmoothStep(0, 1, launch);
        float fov = baseFov - 6 * intro + 7 * speed + (target.IsBoosting ? boostFov : 0);
        lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, fov, 1 - Mathf.Exp(-5 * dt));

        // Keep the chase distance independent of speed and frame rate.
        Vector3 offset = new Vector3(-1.48f * intro, height - 1.24f * intro, -distance + 1.1f * intro);
        float t = Time.time * 19;
        float amount = vibration * Mathf.InverseLerp(115, 210, target.SpeedKph);
        Vector3 jitter = new Vector3(Mathf.PerlinNoise(t, 3) - .5f, Mathf.PerlinNoise(7, t) - .5f, 0);
        Vector3 focus = p + heading * new Vector3(0, .28f - .17f * intro, 5 - 4.85f * intro);
        Vector3 eye = p + heading * offset;
        transform.SetPositionAndRotation(eye + heading * (jitter * (2 * amount)),
            Quaternion.LookRotation(focus - eye, Vector3.up));
    }
}
