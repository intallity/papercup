using UnityEngine;
using UnityEngine.UI;

public sealed class DriveHud : MaskableGraphic
{
    [SerializeField] ArcadeCarController car;
    [SerializeField] MeshFilter road;
    [SerializeField] Text speedLabel;
    [SerializeField] float mapRange = 190;
    Vector3[] route;
    int speed = -1;
    readonly Vector3[] history = new Vector3[72];
    int latest, count;
    static readonly Color32 Ink = new Color32(7, 12, 24, 245);
    static readonly Color32 Ice = new Color32(58, 237, 241, 255);
    static readonly Color32 Ember = new Color32(255, 108, 38, 255);
    static readonly Color32 Dim = new Color32(96, 123, 151, 185);
    static readonly Color32 Snow = new Color32(233, 243, 255, 255);

    protected override void OnEnable()
    {
        base.OnEnable();
        latest = count = 0;
        if (!Application.isPlaying || !road || !road.sharedMesh) return;
        // Sample the centre vertex of every fifth cross-section.
        var verts = road.sharedMesh.vertices;
        route = new Vector3[(verts.Length / 17 - 1) / 5 + 1];
        for (int i = 0; i < route.Length; i++)
            route[i] = road.transform.TransformPoint(verts[85*i+8]);
    }

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        int now = Mathf.RoundToInt(car.SpeedKph);
        if (speed != now)
        {
            speed = now;
            speedLabel.text = speed.ToString();
        }
        var pos = car.transform.position;
        float length = (pos - history[latest]).sqrMagnitude;
        if (length > 400) count = 0;
        if (count == 0 || length > 2.25f)
        {
            latest = (latest + 1) % history.Length;
            history[latest] = pos;
            count = Mathf.Min(count+1,history.Length);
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
        Arc(vh, p, Dim, 110, 2, 0, 360);
        // Fixed seed gives the distressed enamel the same scratches every frame.
        uint seed = 3917;
        for (int i=0;i<1170;i++)
        {
            seed = unchecked(seed*1664525u+1013904223u);
            float x = ((seed >> 8) & 255) - 128f;
            float y = ((seed >> 16) & 255) - 128f;
            if (x*x+y*y>106*106) continue;
            var a=p+new Vector2(x,y);
            Stroke(vh,new Color32(186,170,134,(byte)(18+(seed&47))),a,
                a+new Vector2(1+(seed%17==0?13:seed%4),seed%17==0?4:1),.7f+seed%3*.42f);
        }
        for (int i=0;i<108;i++)
        {
            float a = i * 3.333f;
            float w = 1 + .85f*Mathf.Sin(3.2f*i);
            Arc(vh,p,new Color32(197,171,139,145),113,w,a,a+2.8f);
        }
        for (int i=0;i<21;i++)
        {
            Vector2 a=Dir(16-i*2.7f);
            Stroke(vh,Ember,p+a*100,p+Dir(14-i*2.7f)*113,2.4f);
        }
        Arc(vh,p,new Color32(206,180,133,145),60,1,206,-26);
        Arc(vh, p, Dim, 104, 5, 216, -36);
        Arc(vh, p, Ember, 104, 5, 6, -36);
        Arc(vh, p, new Color32(255,195,84,255), 104, 5, 216, 216-252*value);
        for (int i=0; i<=48; i++)
        {
            Vector2 d = Dir(216 - 5.25f*i);
            Stroke(vh, i>=40 ? Ember : Snow, p+d*96, p+d*(i%4==0 ? 84 : 91), i%4==0 ? 2.6f : 1);
        }
        Vector2 needle = Dir(216 - 252*value);
        Vector2 normal = Vector2.Perpendicular(needle);
        Quad(vh,Ember,p+needle*56,p+needle*107+normal*4,p+needle*114,p+needle*107-normal*4);
        Stroke(vh,Snow,p+needle*73,p+needle*108,1.3f);
        float fill = Application.isPlaying && car ? car.NitroFraction : 1;
        for (int i=0; i<20; i++)
        {
            float a = 222+i*4.85f;
            Arc(vh, p, Dim, 93, 10, a, a+3.8f);
            Arc(vh, p, car && car.IsBoosting ? Snow : Ice, 93, 10, a, a+3.8f*Mathf.Clamp01(20*fill-i));
        }
        DrawMap(vh, new Vector2(r.xMin+121, r.yMin+119));
    }

    void DrawMap(VertexHelper vh, Vector2 p)
    {
        Arc(vh,p,Ink,96,96,0,360);
        Arc(vh,p,Dim,97,2,0,360);
        Arc(vh,p,Ice,99,3,68,112);
        var grid = new Color32(77,108,136,51);
        for(int i=-4;i<=4;i++)
        {
            float d=i*20, l=Mathf.Sqrt(88*88-d*d);
            Stroke(vh,grid,p+new Vector2(d,-l),p+new Vector2(d,l),1);
            Stroke(vh,grid,p+new Vector2(-l,d),p+new Vector2(l,d),1);
        }
        if (route == null || route.Length < 2 || !car) return;
        var tr=car.transform;
        var right=tr.right;
        var forward=tr.forward;
        float scale=84/Mathf.Lerp(mapRange*.9f,mapRange*1.35f,Mathf.InverseLerp(0,200,car.SpeedKph));
        Vector2 centre = Vector2.down*26;
        Vector2 Project(Vector3 world)
        {
            var v=world-tr.position;
            return centre+new Vector2(Vector3.Dot(v,right),Vector3.Dot(v,forward))*scale;
        }
        for(int pass=0;pass<2;pass++)
        {
            Vector2 last=Project(route[0]);
            for(int i=1;i<route.Length;i++)
            {
                Vector2 next=Project(route[i]);
                if (next.sqrMagnitude<84*84 && last.sqrMagnitude<84*84)
                {
                    Vector2 extra=(next-last).normalized*.45f;
                    Stroke(vh,pass==0?Snow:new Color32(49,75,95,255),
                        p+last-extra,p+next+extra,pass==0?14:10);
                }
                last=next;
            }
        }
        Vector2 prev=centre;
        for(int i=0;i<count;i++)
        {
            Vector2 a=Project(history[(latest-i+history.Length)%history.Length]);
            if (a.sqrMagnitude>88*88) break;
            Stroke(vh,new Color32(62,228,242,(byte)(245-i*2)),p+prev,p+a,4);
            if (i%6==0) Arc(vh,p+a,Ice,2.4f,2.4f,0,360);
            prev=a;
        }
        Vector2 north=new Vector2(right.z,forward.z);
        Vector2 tangent=Vector2.Perpendicular(north);
        Vector2 tip=p+north*93;
        Stroke(vh,Ember,tip+tangent*4,tip+north*7,3);
        Stroke(vh,Ember,tip-tangent*4,tip+north*7,3);
        p+=centre;
        Quad(vh,Ink,p+Vector2.up*16,p+new Vector2(13,-13),p+Vector2.down*9,p+new Vector2(-13,-13));
        Quad(vh,Ember,p+Vector2.up*12,p+new Vector2(10,-10),p+Vector2.down*6,p+new Vector2(-10,-10));
    }
}
