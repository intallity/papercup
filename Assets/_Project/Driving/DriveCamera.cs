using UnityEngine;

public sealed class DriveCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0, 3.25f, -7);
    [SerializeField] float follow = 12;

    void LateUpdate()
    {
        Vector3 goal = target.TransformPoint(offset);
        transform.position = Vector3.Lerp(transform.position, goal, 1 - Mathf.Exp(-follow * Time.deltaTime));
        transform.LookAt(target.position + target.forward * 5 + Vector3.up * 0.8f);
    }
}
