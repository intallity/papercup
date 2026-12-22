using UnityEngine;

[RequireComponent(typeof(ArcadeCarController), typeof(Rigidbody))]
public sealed class CarWheelVisuals : MonoBehaviour
{
    [SerializeField] Transform[] front;
    [SerializeField] Transform[] rear;
    [SerializeField, Min(.01f)] float radius = .344f;
    [SerializeField] float steeringAngle = 22f;

    Rigidbody body;
    ArcadeCarController controller;
    float roll;
    float steer;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        controller = GetComponent<ArcadeCarController>();
    }

    void LateUpdate()
    {
        float speed = Vector3.Dot(body.linearVelocity, transform.forward);
        // The FBX faces local -Z. Positive road speed turns around local -X.
        roll = (roll - speed * Time.deltaTime * Mathf.Rad2Deg / radius) % 360f;
        steer = Mathf.MoveTowards(steer, controller.Steering * steeringAngle, 140f * Time.deltaTime);
        Quaternion rotation = Quaternion.AngleAxis(roll, Vector3.right);
        Quaternion turn = Quaternion.AngleAxis(steer, Vector3.up);
        foreach (Transform wheel in front) wheel.localRotation = turn * rotation;
        foreach (Transform wheel in rear) wheel.localRotation = rotation;
    }
}
