using UnityEngine;
using UnityEngine.UI;

public sealed class DriveHud : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] MeshFilter road;
    [SerializeField] float mapRange = 155;
    [SerializeField] Vector3[] extraRoadSegments;
    [SerializeField] Vector3[] routePoints;
    Vector3[] route;
    TrafficVehicle[] traffic;
    static readonly Color32 Border = new(228, 223, 208, 220);
    static readonly Color32 Background = new(15, 17, 18, 220);
    static readonly Color32 RoadEdge = new(65, 65, 62, 255);
    static readonly Color32 RoadFill = new(214, 211, 199, 255);
    static readonly Color32 Player = new(245, 180, 71, 255);

    protected override void OnEnable()
    {
        base.OnEnable();
        traffic = FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None);
        if (routePoints != null && routePoints.Length > 1)
        {
            route = routePoints;
            return;
        }
        if (!road || !road.sharedMesh) return;
        var vertices = road.sharedMesh.vertices;
        if (vertices.Length >= 17 && vertices.Length % 17 == 0)
        {
            route = new Vector3[(vertices.Length / 17 - 1) / 5 + 1];
            for (int i = 0; i < route.Length; i++)
                route[i] = road.transform.TransformPoint(vertices[i * 85 + 8]);
        }
        else
        {
            Debug.LogWarning($"[{name}] Road mesh vertex layout changed ({vertices.Length} verts). Assign routePoints explicitly to keep the radar route.", this);
        }
    }

    void LateUpdate()
    {
        if (Application.isPlaying) SetVerticesDirty();
    }

    static void Stroke(VertexHelper vh, Color32 color, Vector2 a, Vector2 b, float width)
    {
        if ((b-a).sqrMagnitude < .0001f) return;
        var n = Vector2.Perpendicular((b-a).normalized) * width * .5f;
        Quad(vh, color, a+n, b+n, b-n, a-n);
    }

    static void Quad(VertexHelper vh, Color32 color, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero); vh.AddVert(b, color, Vector2.zero);
        vh.AddVert(c, color, Vector2.zero); vh.AddVert(d, color, Vector2.zero);
        vh.AddTriangle(i, i+1, i+2); vh.AddTriangle(i, i+2, i+3);
    }

    static void Circle(VertexHelper vh, Vector2 p, float radius, Color32 color)
    {
        int centre = vh.currentVertCount;
        vh.AddVert(p,color,Vector2.zero);
        const int steps = 48;
        for (int i=0; i<=steps; i++)
        {
            float angle = i * Mathf.PI * 2 / steps;
            vh.AddVert(p + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,color,Vector2.zero);
            if(i>0) vh.AddTriangle(centre, centre+i, centre+i+1);
        }
    }

    // Clip road segments to the inside of the circular radar.
    static bool Clip(ref Vector2 a, ref Vector2 b, float radius)
    {
        Vector2 start = a, delta = b-a;
        float length = Vector2.Dot(delta,delta);
        if (length < .0001f) return false;
        float projection = Vector2.Dot(start,delta);
        float discriminant = projection*projection-length*(start.sqrMagnitude-radius*radius);
        if (discriminant < 0) return false;
        float root = Mathf.Sqrt(discriminant);
        float from = Mathf.Max(0,(-projection-root)/length);
        float to = Mathf.Min(1,(-projection+root)/length);
        if (to <= from) return false;
        a = start+delta*from;
        b = start+delta*to;
        return true;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        Vector2 centre = new(r.xMin+100,r.yMin+101);
        Circle(vh,centre,77,Border);
        Circle(vh,centre,75,Background);
        if (route != null && route.Length > 1 && car)
        {
            var tr = car.transform;
            Vector3 forward = Vector3.ProjectOnPlane(tr.forward,Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up,forward);
            float scale = 68 / Mathf.Max(20, mapRange);
            Vector2 origin = new(0,-15);
            Vector2 Project(Vector3 world)
            {
                Vector3 v = world-tr.position;
                return origin + new Vector2(Vector3.Dot(v,right),Vector3.Dot(v,forward))*scale;
            }
            for (int pass=0; pass<2; pass++)
            {
                Vector2 previous = Project(route[0]);
                for (int i=1;i<route.Length;i++)
                {
                    Vector2 next = Project(route[i]);
                    Vector2 a=previous,b=next;
                    if (Clip(ref a,ref b,67f))
                        Stroke(vh,pass==0?RoadEdge:RoadFill,centre+a,centre+b,pass==0?11:7);
                    previous=next;
                }
                if (extraRoadSegments != null)
                {
                    for (int i=0; i+1<extraRoadSegments.Length; i+=2)
                    {
                        Vector2 a=Project(extraRoadSegments[i]);
                        Vector2 b=Project(extraRoadSegments[i+1]);
                        if (Clip(ref a,ref b,67f))
                            Stroke(vh,pass==0?RoadEdge:RoadFill,centre+a,centre+b,pass==0?11:7);
                    }
                }
            }
            if (traffic != null)
            {
                foreach (var vehicle in traffic)
                {
                    if (!vehicle) continue;
                    Vector2 dot = Project(vehicle.transform.position);
                    if (dot.sqrMagnitude < 65 * 65)
                        Circle(vh, centre + dot, 2.3f, new Color32(126, 184, 197, 255));
                }
            }
            Vector2 north=new(right.z,forward.z);
            Circle(vh,centre+north*75,2.7f,Border);
        }
        Vector2 marker=centre+new Vector2(0,-15);
        Quad(vh,new Color32(15,17,18,255),marker+new Vector2(0,12),marker+new Vector2(9,-9),marker+new Vector2(0,-5),marker+new Vector2(-9,-9));
        Quad(vh,Player,marker+new Vector2(0,9),marker+new Vector2(6,-6),marker+new Vector2(0,-3),marker+new Vector2(-6,-6));
    }
}
