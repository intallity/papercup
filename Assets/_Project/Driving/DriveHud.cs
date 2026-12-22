using UnityEngine;
using UnityEngine.UI;

public sealed class DriveHud : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] MeshFilter road;
    [SerializeField] Text speedLabel, peakLabel;
    [SerializeField] float mapRange = 190;
    Vector3[] route;
    int speed = -1, peak;
    static readonly Color32 Ink = new Color32(7, 12, 24, 245);
    static readonly Color32 Ice = new Color32(58, 237, 241, 255);
    static readonly Color32 Ember = new Color32(255, 108, 38, 255);
    static readonly Color32 Dim = new Color32(96, 123, 151, 185);
    static readonly Color32 Snow = new Color32(233, 243, 255, 255);

    protected override void Start()
    {
        base.Start();
        if (!Application.isPlaying) return;
        // The sandbox road is a strip of left/right vertex pairs.
        var verts = road.sharedMesh.vertices;
        route = new Vector3[verts.Length / 2];
        for (int i = 0; i < route.Length; i++)
            route[i] = road.transform.TransformPoint((verts[2*i] + verts[2*i+1]) * .5f);
    }

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        int now = Mathf.RoundToInt(car.SpeedKph);
        if (speed != now)
        {
            speed = now;
            speedLabel.text = speed.ToString();
            if (speed > peak)
            {
                peak = speed;
                peakLabel.text = peak.ToString("000");
            }
        }
        SetVerticesDirty();
    }

    static Vector2 Dir(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
    }

    static void Quad(VertexHelper vh, Color32 c, Vector2 a, Vector2 b, Vector2 d, Vector2 e)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, c, Vector2.zero);
        vh.AddVert(b, c, Vector2.zero);
        vh.AddVert(d, c, Vector2.zero);
        vh.AddVert(e, c, Vector2.zero);
        vh.AddTriangle(i, i+1, i+2);
        vh.AddTriangle(i, i+2, i+3);
    }

    static void Stroke(VertexHelper vh, Color32 c, Vector2 a, Vector2 b, float width)
    {
        Vector2 v = Vector2.Perpendicular((b-a).normalized) * (.5f * width);
        Quad(vh, c, a+v, b+v, b-v, a-v);
    }

    static void Arc(VertexHelper vh, Vector2 p, Color32 c, float r, float width, float from, float to)
    {
        int steps = Mathf.CeilToInt(Mathf.Abs(to-from) / 4);
        Vector2 a = Dir(from);
        for (int i = 1; i <= steps; i++)
        {
            Vector2 b = Dir(Mathf.Lerp(from, to, (float)i/steps));
            Quad(vh, c, p+a*r, p+b*r, p+b*(r-width), p+a*(r-width));
            a = b;
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        Vector2 p = new Vector2(r.xMax-139, r.yMin+133);
        float value = Mathf.Clamp01(speed / 240f);
        Arc(vh, p, Ink, 109, 109, 0, 360);
        Arc(vh, p, Dim, 109, 1, 0, 360);
        Arc(vh, p, Dim, 104, 5, 216, -36);
        Arc(vh, p, Ember, 104, 5, 6, -36);
        Arc(vh, p, Ice, 104, 5, 216, 216-252*value);
        for (int i=0; i<=48; i++)
        {
            Vector2 d = Dir(216 - 5.25f*i);
            Stroke(vh, i>=40 ? Ember : Snow, p+d*96, p+d*(i%4==0 ? 84 : 91), i%4==0 ? 2.6f : 1);
        }
        Vector2 needle = Dir(216 - 252*value);
        Stroke(vh, Ember, p+needle*79, p+needle*112, 4);
        float fill = Application.isPlaying && car ? car.NitroFraction : 1;
        for (int i=0; i<20; i++)
        {
            float a = 222+i*4.85f;
            Arc(vh, p, Dim, 93, 10, a, a+3.8f);
            Arc(vh, p, car && car.IsBoosting ? Snow : Ice, 93, 10, a, a+3.8f*Mathf.Clamp01(20*fill-i));
        }
        Vector2 top = new Vector2(r.xMax-27, r.yMax-26);
        Quad(vh, Ink, top, top+new Vector2(-177,0), top+new Vector2(-191,-37), top+new Vector2(0,-37));
        Stroke(vh, Ember, top+new Vector2(-176,0), top+new Vector2(-190,-37), 4);
        DrawMap(vh, new Vector2(r.xMin+121, r.yMin+119));
    }

    void DrawMap(VertexHelper vh, Vector2 p)
    {
        Arc(vh,p,Ink,91,91,0,360);
        Arc(vh,p,Dim,92,2,0,360);
        Arc(vh,p,Ice,95,3,68,112);
        for (int i=0;i<12;i++)
        {
            Vector2 d = Dir(i*30);
            Stroke(vh, Dim, p+d*83, p+d*88, 2);
        }
        if (route != null && car)
        {
            var tr = car.transform;
            Vector3 right = tr.right, forward = tr.forward, origin = tr.position;
            Vector2 last = default;
            for (int i=0;i<route.Length;i++)
            {
                Vector3 v = route[i]-origin;
                Vector2 next = new Vector2(Vector3.Dot(v,right),Vector3.Dot(v,forward)) * (83/mapRange);
                if (i>0 && next.sqrMagnitude < 83*83 && last.sqrMagnitude < 83*83)
                {
                    Vector2 extra = (next-last).normalized * .55f;
                    Stroke(vh, Snow, p+last-extra, p+next+extra, 9);
                    Stroke(vh, new Color32(98,120,143,255), p+last-extra, p+next+extra, 6);
                }
                last = next;
            }
        }
        Quad(vh, Ember, p+new Vector2(0,13), p+new Vector2(10,-10), p+new Vector2(0,-6), p+new Vector2(-10,-10));
    }
}
