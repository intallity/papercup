using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Rigidbody),typeof(ArcadeCarController))]
public sealed class SkidMarks : MonoBehaviour
{
    [SerializeField] Material rubber;
    [SerializeField] Transform[] rearWheels;
    [SerializeField] float slipThreshold = 2.1f;
    const int Capacity = 1536;
    readonly Vector3[] points = new Vector3[Capacity*4];
    readonly Vector2[] uv = new Vector2[Capacity*4];
    readonly Vector3[] last = new Vector3[2];
    readonly bool[] linked = new bool[2];
    Mesh mesh;
    Rigidbody body;
    ArcadeCarController car;
    int cursor;
    GameObject holder;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        car = GetComponent<ArcadeCarController>();
        holder = new GameObject("Tyre marks", typeof(MeshFilter), typeof(MeshRenderer));
        mesh = new Mesh { name = "Skid buffer" };
        mesh.MarkDynamic();
        int[] indices = new int[Capacity*6];
        for (int i=0; i<Capacity; i++)
        {
            int k=i*6, p=i*4;
            indices[k]=p; indices[k+1]=indices[k+3]=p+1;
            indices[k+2]=indices[k+4]=p+2; indices[k+5]=p+3;
        }
        mesh.vertices = points;
        mesh.triangles = indices;
        holder.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = holder.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = rubber;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    void FixedUpdate()
    {
        bool changed = false;
        float lateral = Mathf.Abs(Vector3.Dot(body.linearVelocity, transform.right));
        for (int i=0; i<2; i++)
        {
            if (car.Contacts < 2 || lateral < slipThreshold ||
                !Physics.Raycast(rearWheels[i].position + Vector3.up*.12f, Vector3.down,
                    out RaycastHit hit, .75f, 1, QueryTriggerInteraction.Ignore))
            {
                linked[i] = false;
                continue;
            }
            Vector3 p = hit.point + hit.normal * .025f;
            Vector3 delta = p - last[i];
            if (linked[i] && delta.sqrMagnitude < .01f) continue;
            if (linked[i] && delta.sqrMagnitude < 9)
            {
                int k = cursor * 4;
                cursor = (cursor+1)%Capacity;
                Vector3 side = Vector3.Cross(hit.normal, delta.normalized)*.126f;
                Vector3 overlap = delta.normalized*.024f;
                points[k] = last[i]-side-overlap;
                points[k+1] = last[i]+side-overlap;
                points[k+2] = p-side+overlap;
                points[k+3] = p+side+overlap;
                uv[k] = uv[k+2] = new Vector2(0, Time.time);
                uv[k+1] = uv[k+3] = new Vector2(1, Time.time);
                changed = true;
            }
            last[i] = p;
            linked[i] = true;
        }
        if (!changed) return;
        mesh.vertices = points;
        mesh.uv = uv;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (holder) Destroy(holder);
        if (mesh) Destroy(mesh);
    }
}
