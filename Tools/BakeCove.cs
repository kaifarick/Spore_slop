// Editor authoring for the arch-side hazel and crab den. No generator runs in a player.
// unity command script run --file Tools/BakeCove.cs --entry BakeCove.Build --project-path "$PWD"
// BuildPocket updates only the folding reeds at the right shoal.
// BuildLeaves updates only the shared spring leaf at the eastern ledge.
// BuildDen bakes just the den. Preview and PreviewDen leave the prefab untouched.
// Start a fresh run after baking so the crab surveys the final walls.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using SporeSlop.NetworkPlay;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

public static class BakeCove
{
    const string Prefab = "Assets/_Project/Prefabs/NetworkForage.prefab";
    const string CrabPrefab = "Assets/_Project/Prefabs/NetworkCrab.prefab";
    const string Folder = "Assets/_Project/Models/SaltBay/";
    const string Arch = "Arch rosette";

    // One ramp per surface. Wood grain and strata use the same material as the leaves.
    enum Ink { Deep, Jade, Lime, Kelp, Coral, Cream, Bark, Ring, Sprout, Slate, Vein, Salt, Clay, Ochre }
    static readonly string[] Ramps = {
        "193833 315944 668765", "253f32 4d7952 95af73", "455d36 849f56 b8c57c",
        "183933 3b6958 7e9f74", "673937 984b36 c7835b", "b38a4d e8c37b f4dc9d",
        "322625 695040 b0976c", "271e20 4d382b 846745", "574034 92704f b39368",
        "202f38 4a5a60 929384", "172d36 374e56 788782", "414647 797668 b9ad92",
        "7a4c4a b57659 e8ac77", "d48b5e e9b47e ffda98"
    };

    static Color Tint(string hex)
    {
        if (!ColorUtility.TryParseHtmlString("#" + hex, out Color c)) throw new FormatException(hex);
        return c;
    }

    static Texture2D Palette()
    {
        const int n = 128;
        var tex = new Texture2D(n, Ramps.Length, TextureFormat.RGBA32, false) {
            name = "CoveRamps", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        };
        for (int row = 0; row < Ramps.Length; ++row)
        {
            var c = Ramps[row].Split(' ').Select(Tint).ToArray();
            for (int x = 0; x < n; x++)
            {
                float t = x / (n - 1f);
                Color col = t < .5f ? Color.Lerp(c[0], c[1], 2*t) : Color.Lerp(c[1], c[2], 2*t-1);
                tex.SetPixel(x, row, col);
            }
        }
        tex.Apply();
        return tex;
    }

    sealed class Shape
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();

        // Closed sides, shared end points at poles, no normal seam along the back.
        public void Skin(Ink ink, int steps, int sides, Func<float,float,Vector3> point, bool poles = true,
                         Func<float,float,float> shade = null)
        {
            int last = -1;
            for (int j = 0; j <= steps; j++)
            {
                float t = (float)j / steps;
                int start = vertices.Count;
                bool pole = poles && (j == 0 || j == steps);
                for (int i = 0; i < (pole ? 1 : sides); ++i)
                {
                    float angle = 2*PI*i/sides;
                    vertices.Add(point(angle,t));
                    uv.Add(new Vector2(Clamp01(shade?.Invoke(angle,t) ?? t), ((int)ink+.5f)/Ramps.Length));
                }
                if (j > 0) for (int i = 0; i < sides; ++i)
                {
                    int next = (i+1)%sides;
                    int a = last + (poles && j == 1 ? 0 : i);
                    int b = start + (pole ? 0 : i);
                    if (!(poles && j == 1)) { indices.Add(a); indices.Add(b); indices.Add(last+next); }
                    if (!pole) { indices.Add(poles && j == 1 ? last : last+next); indices.Add(b); indices.Add(start+next); }
                }
                last = start;
            }
        }

        // Keep the bevel between strata, split normals at large fractures.
        public void Plate(Ink ink,Vector3[,] rings,float[,] shade)
        {
            int n=rings.GetLength(1);
            int top=rings.GetLength(0)-1;
            void Corner(int j,int i)
            {
                vertices.Add(rings[j,i]);
                uv.Add(new Vector2(Clamp01(shade[j,i]),((int)ink+.5f)/Ramps.Length));
            }
            for(int i=0;i<n;i++)
            {
                int next=(i+1)%n;
                Corner(0,i);
                for(int j=1;j<=top;j++)
                {
                    int k=vertices.Count;
                    Corner(j,i);
                    if(j<top) Corner(j,next);
                    if(j>1) indices.AddRange(new[]{k-2,k,k-1});
                    if(j<top) indices.AddRange(new[]{k-1,k,k+1});
                }
            }
        }

        public Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Drop(Ink ink, Vector3 p, Vector3 r, float roll = 0, float tilt = 0, int n = 10)
        {
            var q = Quaternion.Euler(tilt,0,roll);
            Skin(ink, n/2, n, (a,t) => p + q * new Vector3(
                r.x*Sin(PI*t)*Cos(a), -r.y*Cos(PI*t), r.z*Sin(PI*t)*Sin(a)));
        }

        // A folded blade with a tapered end. Let one edge turn into the light.
        public void Paddle(Ink ink, Vector3 p, float yaw, float length, float rise, float arch,
                           float width, bool spots = false, int n = 10)
        {
            var q = Quaternion.Euler(0,yaw,0);
            Vector3 Surface(float a, float t)
            {
                float f = Max(0,Sin(PI*t));
                float phase = yaw * Deg2Rad;
                float edge = Cos(a);
                float curl = .46f*Sin(phase*3.1f+t*3.5f)*t;
                float w = width*Pow(f,.71f)*(.96f+.11f*t);
                float across = w*edge*(1f+.052f*Sin(t*22+phase)*edge);
                float fold = w*(.161f*Sin(a)-.26f*Abs(edge));
                float y = rise*t + arch*4*t*(1-t);
                var normal = new Vector3(0,-length,rise + arch*4*(1-2*t)).normalized;
                float offset = across*Cos(curl)-fold*Sin(curl)+width*.21f*f*Sin(phase*2);
                return p + q*(new Vector3(offset,y,length*t) +
                              normal*(across*Sin(curl)+fold*Cos(curl)));
            }
            int sides = n>=10 ? 12 : n; // Include the centre fold in each ring with a vein.
            Skin(ink, n, sides, Surface);
            if (n>=10 && width>=.14f)
            {
                // Use the blade's own stations so the vein follows its folds.
                Skin(ink == Ink.Lime ? Ink.Sprout : Ink.Lime,n,4,(a,t) => {
                    float r = .018f*width*Pow(Max(0,Sin(PI*t)),.55f)*(1.55f-1.25f*t);
                    var normal = new Vector3(0,-length,rise + arch*4*(1-2*t)).normalized;
                    return Surface(1.5f*PI,t)+q*(Vector3.right*(r*Cos(a))+normal*(r*.69f*Sin(a)));
                });
            }
            if (!spots) return;
            void Seed(float a, float t, float s) => Drop(Ink.Cream, Surface(a*PI,t), Vector3.one*(s*width),0,0,8);
            Seed(1.43f,.68f,.055f);
            Seed(1.62f,.61f,.038f);
        }
    }


    // The top and the short leaf shoots still meet the authored bend pivots.
    static Vector3 Axis(float t) => new(.104f*Sin(2*PI*t)+.05f*Sin(PI*t),1.82f*t,
                                         -.16f*t+.065f*Sin(2*PI*t)-.067f*Sin(PI*t));
    static float Flute(float a, float t)
    {
        float s=a+.21f*Sin(6*t+a)+.32f*t;
        return .54f*Cos(6*s+.3f)+.29f*Sin(11*s+2*t)+.17f*Sin(17*s-5*t);
    }

    static Vector3 Wood(float a, float t)
    {
        float flare=Pow(1-t,6);
        float radius=.109f+.096f*(1-t)+.058f*flare+.033f*Pow(t,8);
        float r=radius*(1f+(.14f+.13f*flare)*Flute(a,t)+.065f*Sin(a*3+9*t));
        return Axis(t)+new Vector3(r*Cos(a),0,r*Sin(a));
    }

    static Mesh Stem()
    {
        var m=new Shape();
        m.Skin(Ink.Bark,18,42,Wood,false,(a,t)=>
            .29f+.31f*t+.20f*Flute(a,t)+.075f*Sin(19*a+.42f*Sin(11*t))+.046f*Sin(57*a+21*t)-.24f*Pow(t,7));

        // A few broken leaf scars follow the spiral of the crown. Each ridge
        // ends inside the trunk, leaving uninterrupted grain on the other side.
        for(int i=0;i<7;i++)
        {
            float mid=.087f+.113f*i;
            float theta=2.4f*i+.5f;
            m.Skin(i%3==0?Ink.Ring:Ink.Sprout,14,6,(a,t)=>{
                float angle=theta+(t-.5f)*(1.65f+.41f*Cos(theta));
                float amount=Sin(PI*t);
                float y=mid+.051f*(t-.5f)-.02f*amount-.008f*Sin(a)*amount;
                var dir=new Vector3(Cos(angle),0,Sin(angle));
                return Wood(angle,y)+dir*(amount*(.012f+.013f*Cos(a))-.010f);
            },true,(a,t)=>.42f+.18f*Sin(a)+.11f*Sin(t*12));
        }
        m.Paddle(Ink.Jade,Axis(.32f),-120,.59f,.24f,.13f,.176f);
        m.Paddle(Ink.Lime,Axis(.33f),-162,.41f,.39f,.075f,.15f);
        m.Paddle(Ink.Kelp,Axis(.34f),153,.52f,.06f,.16f,.14f,true);
        m.Paddle(Ink.Jade,Axis(.73f),25,.54f,.115f,.135f,.14f,true);
        m.Paddle(Ink.Lime,Axis(.73f),-22,.42f,.27f,.105f,.134f);
        return m.Finish("CoveStem");
    }

    // Fixed roots taper into the beach. The short forward side is where
    // the low fruit lands. Do not bend the exposed roots with the stem.
    static void Roots(Shape m)
    {
        foreach(float yaw in new[]{.1f, 1.18f, 2.3f, 3.32f, 4.65f, 5.26f})
        {
            float reach=.68f+.12f*Cos(yaw*2.7f)-.23f*Max(Cos(yaw),0)-.29f*Max(Sin(yaw),0);
            float rise=.43f+.125f*Cos(3.7f*yaw);
            m.Skin(Ink.Bark,13,9,(a,t)=>{
                float angle=yaw+.25f*Sin(t*4+yaw);
                var dir=new Vector3(Cos(angle),0,Sin(angle));
                var side=new Vector3(-dir.z,0,dir.x);
                float r=(.127f-.079f*t)*(1+.12f*Sin(4*a+5*t));
                var p=new Vector3(.07f,0,0)*(1-t)+dir*(.095f+reach*Pow(t,1.3f));
                p.y=rise*Pow(1-t,2.4f)+.063f*Sin(t*PI)-.062f*t;
                return p+r*(side*Cos(a)+(Vector3.up*t+dir*(1-t)).normalized*Sin(a));
            },false,(a,t)=>.36f+.15f*Sin(a)+.14f*Sin(4*a+2*t)-.20f*t);
        }
    }

    static Mesh Crown()
    {
        var m = new Shape();
        m.Drop(Ink.Deep,new Vector3(0,.01f,0),new Vector3(.24f,.18f,.24f),0,0,18);
        for (int i=0; i<7; ++i)
        {
            float yaw = 5+360f*i/7 + 7f*Sin(4*i);
            // Lift the leaves facing the approach so the player's forehead is clear.
            float approach = Max(0,Sin(yaw*Deg2Rad));
            float length = .91f+.19f*Sin(i*2.7f)-.14f*approach;
            m.Paddle(i%2==0?Ink.Kelp:Ink.Deep, Vector3.up*.015f,yaw,length,
                     -.17f+.125f*Sin(i*2.35f)+.42f*approach,.195f,.247f,i==1||i==3||i==6,14);
        }
        for (int i=0; i<6; ++i)
        {
            float yaw = i==0 ? 21 : 31+i*60+7f*Cos(9*i);
            float lift = i==0 ? .19f : .075f;
            m.Paddle(i%3==0?Ink.Lime:Ink.Jade,Vector3.up*lift,yaw,.71f+.085f*Cos(i*2.8f),
                     .28f-.17f*Cos(yaw*Deg2Rad)+.055f*Sin(yaw*Deg2Rad),.16f,i==0?.17f:.206f,i==1,14);
        }
        m.Paddle(Ink.Lime,new Vector3(0,.1f,0),201,.43f,.65f,.14f,.177f,true,14);
        m.Paddle(Ink.Jade,new Vector3(0,.1f,0),137,.47f,.54f,.16f,.18f,false,14);
        m.Skin(Ink.Lime,12,10,(a,t) => new Vector3(.084f*Cos(a),.68f*t,.44f*t*t+.076f*Sin(a)),false);
        // The socket stays on the branch after the physical nut detaches.
        var cup = new Vector3(0,.565f,.39f);
        m.Drop(Ink.Sprout,cup,new Vector3(.15f,.085f,.155f));
        for (int i=0; i<5; ++i)
            m.Paddle(Ink.Lime,cup,i*72,.282f,.115f,-.044f,.086f,false,8);
        return m.Finish("CoveCrown");
    }

    static float Round(float x,float power) => Sign(x)*Pow(Abs(x),power);

    // Each water-worn ledge has a slightly sunken seam and an angled cap.
    static void Rock(Shape m, Ink ink, Vector3 p, Vector3 r, float yaw, int n = 14)
    {
        float seed=p.z*31+p.x*19;
        var q = Quaternion.Euler(0,yaw,0);
        bool slab=r.x>.36f;
        float[] h={-1,-.48f,-.21f,-.08f,.02f,.13f,.36f,.42f,.48f,.65f,.73f,.81f,1};
        float[] w={0,.91f,1,.985f,.91f,.963f,.913f,.897f,.883f,.844f,.812f,.72f,0};
        float[] lit={.08f,.18f,.31f,.43f,.19f,.46f,.49f,.65f,.54f,.6f,.78f,.90f,.8f};
        // Small chips need a bevel only, with no secondary strata.
        if(!slab)
        {
            h=new[]{-1f,-.35f,.4f,.79f,1f};
            w=new[]{0f,1f,.88f,.65f,0f};
            lit=new[]{.1f,.38f,.63f,.83f,.83f};
        }
        int sides=slab ? Max(9,n-6) : 7;
        var rings=new Vector3[h.Length,sides];
        var shade=new float[h.Length,sides];
        for(int i=0;i<sides;i++)
        {
            float a=2*PI*i/sides;
            float cut=.78f+.13f*Sin(seed*2);
            float slope=.19f*Cos(3*a+seed*3)+.14f*Sin(a+seed);
            float erosion=(slab?.146f:.09f)*Sin(a*3+seed)+.093f*Cos(a*4-seed);
            for(int j=0;j<h.Length;j++)
            {
                float radius=w[j]*(1+erosion-.075f*h[j]*Sin(a*5+seed));
                float x=Round(Cos(a),cut)*radius;
                float z=Round(Sin(a),.78f)*radius;
                float y=h[j]+.21f*x+.13f*z+slope*radius;
                if(j>=6 && j<=8) y+=.068f*Sin(seed+4*a);
                rings[j,i]=p+q*Vector3.Scale(r,new Vector3(x+.18f*h[j],y,z-.11f*h[j]));
                float seam=j==7 && slab ? .16f*Max(0,Cos(a+seed)) : 0;
                shade[j,i]=lit[j]+seam+.095f*Sin(a*3+seed)+.086f*Sin(a*7-seed+h[j]);
            }
        }
        m.Plate(ink,rings,shade);
    }

    // Low fixed plants sit in cracks between the stones. The tall meadow
    // grasses are authored in BrineRun and keep their contact and wind data.
    static void Tuft(Shape m, Vector3 p, float scale, float yaw, bool dry)
    {
        for (int j=0; j<11; ++j)
        {
            float angle = yaw+j*137.5f;
            float phase = angle*Deg2Rad;
            float reach = (.62f+.32f*Cos(phase*2.4f))*scale;
            var ink = dry && j%5==1 ? Ink.Sprout : j%3==0 ? Ink.Lime : Ink.Kelp;
            var basePoint = p + new Vector3(.045f*Sin(phase),-.018f,.045f*Cos(phase))*scale;
            m.Paddle(ink,basePoint,angle,.47f*reach,(.36f*scale-.28f*reach)+.086f*scale*Sin(phase),
                     (.076f+.041f*Cos(j))*scale,scale*(.043f+.015f*Cos(phase)),false,6);
        }
    }

    static void Cups(Shape m,Vector3 p,float scale)
    {
        // A small group of flared tidal sponges with recessed centres.
        void Cup(Vector3 root,float size,float lean)
        {
            var q = Quaternion.Euler(0,0,lean);
            float[] heights = {0,.28f,.61f,.85f,.95f,1,.95f,.84f,.67f};
            float[] widths = {.19f,.222f,.182f,.252f,.249f,.204f,.165f,.142f,.08f};
            m.Skin(Ink.Coral,8,10,(a,t) => {
                int i = RoundToInt(t*8);
                return root+q*(new Vector3(widths[i]*Cos(a),heights[i]+.013f*Sin(3*a),widths[i]*Sin(a))*size);
            },false);
            m.Drop(Ink.Ring,root+q*(Vector3.up*.71f*size),new Vector3(.134f,.045f,.134f)*size,lean,0,8);
        }
        Cup(p,scale,8);
        Cup(p+new Vector3(.16f,0,-.24f)*scale,.76f*scale,-17);
        Cup(p+new Vector3(.08f,0,.24f)*scale,.61f*scale,-12);
    }


    static Mesh Shore()
    {
        var m = new Shape();
        Roots(m);
        var foot = new Vector3(0,.085f,0);
        // Keep the low fruit's roll-out clear on the +Z side.
        for(int i=0; i<8; ++i)
        {
            float yaw = 23+i*45;
            float length = .59f-.16f*Cos(yaw*Deg2Rad)+.072f*Sin(i);
            m.Paddle(i%2==0?Ink.Deep:Ink.Kelp,foot,yaw,length,.047f,.104f,.176f,false,10);
        }
        for(int i=0; i<6; ++i)
            m.Paddle(i%2==0?Ink.Jade:Ink.Kelp,foot,1+i*60,.47f,.36f+.13f*Sin(i*3.5f),.09f,.148f,i==1||i==2);

        // Existing ground ends at x = -3.1 in the first rosette's local frame.
        // Tuck the big silhouettes into the cliff, leaving the playable edge open.
        Rock(m,Ink.Vein,new Vector3(-3.89f,-.41f,-2.36f),new Vector3(.91f,1.53f,1.28f),-22,20);
        Rock(m,Ink.Slate,new Vector3(-3.48f,-.24f,-1.47f),new Vector3(.61f,.72f,.81f),27,16);
        Rock(m,Ink.Salt,new Vector3(-3.49f,-.39f,-.72f),new Vector3(.54f,.67f,.54f),-15);
        Rock(m,Ink.Vein,new Vector3(-3.76f,-.29f,2.4f),new Vector3(.81f,1.08f,1.35f),37,20);
        Rock(m,Ink.Slate,new Vector3(-3.45f,-.18f,1.42f),new Vector3(.62f,.60f,.66f),-32);
        Rock(m,Ink.Salt,new Vector3(-3.38f,-.21f,3.54f),new Vector3(.57f,.51f,.72f),16);
        Rock(m,Ink.Slate,new Vector3(-3.65f,-.53f,4.24f),new Vector3(.76f,1f,.88f),30);
        // Smaller chips below the eroded faces, kept outside the running lane.
        Rock(m,Ink.Slate,new Vector3(-3.74f,.56f,-2.52f),new Vector3(.84f,.58f,1.08f),-21);
        Rock(m,Ink.Salt,new Vector3(-3.28f,.41f,-1.92f),new Vector3(.39f,.21f,.54f),-12);
        Rock(m,Ink.Slate,new Vector3(-3.72f,.33f,2.52f),new Vector3(.76f,.49f,1.07f),36);
        Rock(m,Ink.Vein,new Vector3(-3.48f,-.08f,.52f),new Vector3(.58f,.39f,.77f),31);
        Rock(m,Ink.Vein,new Vector3(-3.41f,-.11f,-2.52f),new Vector3(.66f,.55f,.81f),-22);
        Rock(m,Ink.Slate,new Vector3(-3.36f,.02f,2.43f),new Vector3(.5f,.39f,.79f),19);
        Rock(m,Ink.Vein,new Vector3(-3.36f,-.18f,1.02f),new Vector3(.66f,.46f,.79f),29);
        for(int i=0;i<24;i++)
        {
            float s=.045f+.064f*(1+Cos(i*5.12f));
            var p=new Vector3(-2.87f+.33f*Sin(4.12f*i),.029f,-3.6f+.335f*i);
            Rock(m,i%4==0?Ink.Salt:Ink.Slate,p,new Vector3(1,.52f,1.52f)*s,i*137f,8);
        }
        Tuft(m,new Vector3(-3.29f,.30f,-1.03f),1.25f,40,false);
        Tuft(m,new Vector3(-3.07f,.04f,-.32f),.92f,15,true);
        Cups(m,new Vector3(-3.53f,1.04f,-2.4f),.61f);
        Cups(m,new Vector3(-3.06f,.12f,-1.8f),.45f);
        Tuft(m,new Vector3(-3.16f,.06f,1.09f),1.1f,38,false);
        Tuft(m,new Vector3(-3.47f,.69f,2.94f),1.28f,33,false);
        Cups(m,new Vector3(-3.53f,.7f,2.26f),.52f);
        Cups(m,new Vector3(-3.11f,.19f,3.51f),.35f);
        Tuft(m,new Vector3(-3.24f,.425f,4.03f),.91f,21,true);

        // Low mats extend the existing wind-swept flowers and the near shingle.
        Tuft(m,new Vector3(-1.16f,.024f,-.65f),.82f,33,false);
        Tuft(m,new Vector3(-1.35f,.036f,.27f),.89f,85,false);
        Tuft(m,new Vector3(-1.8f,.027f,-.26f),.88f,-60,true);
        Tuft(m,new Vector3(1.79f,.028f,1.4f),.82f,-60,false);
        Tuft(m,new Vector3(2.29f,.08f,1.72f),.80f,25,true);
        Rock(m,Ink.Vein,new Vector3(2.13f,-.154f,1.98f),new Vector3(.43f,.39f,.44f),41);
        Rock(m,Ink.Slate,new Vector3(1.56f,-.088f,1.98f),new Vector3(.30f,.24f,.37f),-20);

        void Pebbles(float x, float z, float size)
        {
            var p = new Vector3(x,.022f,z);
            Rock(m,Ink.Salt,p,new Vector3(.24f,.118f,.163f)*size,28,10);
            Rock(m,Ink.Clay,p+new Vector3(.076f,0,.2f)*size,new Vector3(.16f,.094f,.12f)*size,14,10);
            Rock(m,Ink.Slate,p+new Vector3(.26f,0,.05f)*size,new Vector3(.099f,.07f,.08f)*size,42,10);
            m.Drop(Ink.Ochre,p+new Vector3(.14f,0,-.222f)*size,new Vector3(.08f,.046f,.06f)*size,0,0,8);
        }
        Pebbles(-.53f,-.69f,.9f);
        Pebbles(.24f,-.48f,.64f);
        Pebbles(-1.27f,.58f,.78f);
        Pebbles(-2.87f,1.95f,1.25f);
        Pebbles(-3.05f,.3f,1f);
        Pebbles(-2.94f,-1.63f,1.09f);
        Pebbles(1.39f,1.36f,.81f);
        return m.Finish("CoveShore");
    }

    static T Save<T>(T value, string extension) where T : Object
    {
        string path = Folder + value.name + extension;
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old) { AssetDatabase.CreateAsset(value,path); return value; }
        // Replacing only the serialized bytes can leave an already drawn mesh
        // using its old vertex buffer until the Editor is reopened.
        if (value is Mesh src && old is Mesh dst)
        {
            dst.Clear();
            dst.vertices = src.vertices;
            dst.normals = src.normals;
            dst.uv = src.uv;
            dst.triangles = src.triangles;
            dst.UploadMeshData(false);
        }
        else if (value is Texture2D ramp && old is Texture2D texture &&
                 ramp.width == texture.width && ramp.height == texture.height)
        {
            texture.SetPixels32(ramp.GetPixels32());
            texture.Apply();
        }
        else EditorUtility.CopySerialized(value,old);
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(value);
        return old;
    }

    static string Dress(Transform bush, bool save)
    {
        var stem = bush.Find("Bent stem");
        var parts = new[]{bush,stem,stem.Find("Crown")};
        var meshes = new[]{Shore(),Stem(),Crown()};
        var colors = Palette();
        var paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="Cove"};
        paint.SetTexture("_BaseMap",save?Save(colors,".asset"):colors);
        paint.SetFloat("_Smoothness",.13f);
        // Match URP's Inspector setup even when a rebake runs without a material inspector.
        BaseShaderGUI.SetMaterialKeywords(paint);
        if (save) paint=Save(paint,".mat");
        var oldPaint = bush.GetComponent<MeshRenderer>().sharedMaterial;
        for (int i=0;i<parts.Length;++i)
        {
            var filter = parts[i].GetComponent<MeshFilter>();
            var old = filter.sharedMesh;
            filter.sharedMesh = save?Save(meshes[i],".asset"):meshes[i];
            parts[i].GetComponent<MeshRenderer>().sharedMaterial=paint;
            if (!save && !AssetDatabase.Contains(old) && old.name == meshes[i].name) Object.Destroy(old);
        }
        if (!save && !AssetDatabase.Contains(oldPaint) && oldPaint.name == paint.name)
        {
            Object.Destroy(oldPaint.GetTexture("_BaseMap"));
            Object.Destroy(oldPaint);
        }
        return string.Join(", ",parts.Select(p=>p.GetComponent<MeshFilter>().sharedMesh)
           .Select(m=>m.name+" "+m.vertexCount+" verts "+m.triangles.Length/3+" tris"));
    }

    // The hollow opens across the trail. Keep the southern cache and the dry
    // path at x=17.3 clear. Coordinates are relative to the old Cave anchor.
    static string Den(Transform den, bool save)
    {
        var m = new Shape();
        var paint = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Cove.mat");
        if (!paint) throw new InvalidOperationException("Run BakeCove.Build first");
        var boxes = den.GetComponents<BoxCollider>();
        int used = 0;
        BoxCollider Block(Vector3 center, Vector3 size)
        {
            var box = used < boxes.Length ? boxes[used] : den.gameObject.AddComponent<BoxCollider>();
            ++used;
            box.center = center;
            box.size = size;
            return box;
        }

        // Chamfered basalt beds. Keep the vertical faces within a few cm
        // of the box so a camera beside a wall never goes inside a stone.
        void Bed(Ink ink, Vector3 center, Vector3 size, float lean, float light)
        {
            float seed = center.x*7 + center.z*4 + center.y*11;
            float w = size.x*.5f, d = size.z*.5f;
            float cut = Min(.34f, Min(w,d)*.51f);
            float bevel = Min(.12f,size.y*.27f);
            float[] x = { w, w,w-cut, .31f*w,-w+cut,-w,-w,-w,-w+cut,-.26f*w,w-cut,w };
            float[] z = { 0,d-cut,d,d,d,d-cut,0,-d+cut,-d,-d,-d,-d+cut };
            float[] h = { -.5f,-.5f,-.5f+bevel/size.y, .01f,.43f-bevel/size.y,.5f-bevel/size.y,.5f,.5f };
            float[] tint = { .04f,.16f,.34f,.48f,.54f,.67f,.83f,.81f };
            var points = new Vector3[h.Length,x.Length];
            var shades = new float[h.Length,x.Length];
            for (int j=0; j<h.Length; ++j)
            for (int i=0; i<x.Length; ++i)
            {
                float v = Sin(seed+2.4f*i);
                float y = size.y*h[j];
                var point = new Vector3(0,y,0);
                if (j>0 && j<h.Length-1)
                {
                    float b = j==1 || j==6 ? bevel : .029f;
                    b += .042f*Sin(i*3.1f+seed)+.043f*Cos(j*.82f+seed);
                    point.x = x[i] + .052f*v - b * Sign(x[i]);
                    point.z = z[i] + .046f*Cos(3*i+seed+j*.44f) - b * Sign(z[i]);
                    point.y += lean*x[i]/w + Min(size.y*.115f,.135f)*v;
                }
                points[j,i] = center+point;
                shades[j,i] = tint[j]*light+.17f*v+.10f*Sin(7*seed+4*i+j);
            }
            m.Plate(ink,points,shades);
        }
        void Wall(BoxCollider box, float lean, float joint)
        {
            Vector3 foot = box.center-Vector3.up*(box.size.y*.5f);
            void Layer(Ink ink, float lower, float upper, float shift, float light)
            {
                var size = new Vector3(box.size.x+shift,upper-lower,box.size.z+shift);
                Bed(ink,foot+Vector3.up*((lower+upper)*.5f),size,lean,light);
            }
            Layer(Ink.Vein, -.2f,joint, .023f,.74f);
            Layer(Ink.Slate,joint-.17f,box.size.y,-.015f,.94f);
        }

        var front = Block(new Vector3(0,1.6f,0),new Vector3(2.78f,3.28f,1.19f));
        var rear = Block(new Vector3(.24f,1.6f,3.39f),new Vector3(2.71f,3.28f,.94f));
        var roof = Block(new Vector3(.11f,3.51f,1.65f),new Vector3(2.51f,.7f,3.77f));
        var fin = Block(new Vector3(-3.17f,1.2f,2.77f),new Vector3(.85f,2.48f,1.66f));
        Wall(front,-.21f,1.45f);
        Wall(rear,.18f,1.18f);
        Wall(fin,.12f,.58f);
        Bed(Ink.Vein,roof.center,roof.size,-.075f,1.21f);

        // Stepped caps, split faces and wedges at the feet break up the
        // outline without extending into the crossing at standing height.
        void Shard(Ink ink,float x,float y,float z,float w,float h,float d,float yaw=0)
            => Rock(m,ink,new Vector3(x,y,z),new Vector3(w,h,d),yaw,18);
        Shard(Ink.Slate,-.45f,3.29f,-.01f,1.17f,.56f,.76f,-9);
        Shard(Ink.Vein,.83f,3.2f,.055f,.55f,.39f,.66f,7);
        Shard(Ink.Salt,-.76f,3.66f,.15f,.63f,.28f,.47f,9);
        Shard(Ink.Slate,.38f,3.56f,2.99f,1.24f,.62f,.72f,-5);
        Shard(Ink.Salt,.72f,3.91f,3.16f,.67f,.31f,.42f,21);
        Shard(Ink.Slate,-.58f,3.22f,3.51f,.64f,.51f,.56f,-5);
        Shard(Ink.Slate,-1.07f,3.45f,1.12f,.51f,.36f,.81f,14);
        Shard(Ink.Vein,.95f,3.29f,2.35f,.48f,.44f,.98f,-12);
        Shard(Ink.Vein,-1.15f,1.39f,-.39f,.34f,1.81f,.46f,7);
        Shard(Ink.Slate,.98f,1.62f,-.46f,.48f,1.28f,.29f,7);
        Shard(Ink.Slate,.16f,2.16f,-.47f,.83f,.69f,.31f,-4);
        Shard(Ink.Vein,-.13f,1.45f,3.75f,.63f,1.94f,.31f,1);
        Shard(Ink.Slate,.93f,.57f,3.86f,.55f,1.12f,.27f,28);
        Shard(Ink.Vein,-.86f,.34f,3.77f,.36f,.81f,.36f);
        Shard(Ink.Vein,-3.22f,2.24f,3.15f,.49f,.65f,.62f,13);
        Shard(Ink.Slate,-3.43f,.74f,2.51f,.32f,1.34f,.52f,15);
        Shard(Ink.Vein,-3.52f,.13f,3.34f,.36f,.68f,.36f);
        Shard(Ink.Slate,-1.19f,.32f,.33f,.34f,.94f,.38f);
        Shard(Ink.Slate,-.98f,.15f,3.05f,.41f,.77f,.28f);
        Shard(Ink.Vein,1.17f,.37f,.29f,.31f,1.13f,.46f);
        Shard(Ink.Slate,1.29f,.27f,3.13f,.35f,.87f,.34f);

        // Dark, low crab doorway faces the striking stone. The player runs
        // behind this face, through the full-height openings on either side.
        var mouth = new Vector3(-.06f,.045f,-.596f);
        m.Skin(Ink.Ring,10,20,(a,t) => mouth+new Vector3(
            .85f*Sin(PI*t)*Cos(a),-1.08f*Cos(PI*t),.085f*Sin(PI*t)*Sin(a)-.11f),
            true,(a,t) => .04f+.25f*Pow(Abs(Cos(a)),6));
        for (int i=-2; i<=2; i++)
        {
            float angle = i*.64f;
            Rock(m,i==0 || i==-2 ? Ink.Salt : Ink.Slate,
                mouth+new Vector3(.92f*Sin(angle),1.11f*Cos(angle),-.087f),
                new Vector3(.38f,.37f,.175f),i*7,16);
        }

        // Mark each exit with a different silhouette. Rusty
        // anemones face the cache. Wind-stripped grasses face the water.
        void Edge(Vector3 foot,int count,float yaw)
        {
            var q = Quaternion.Euler(0,yaw,0);
            for (int i=0; i<count; i++)
            {
                float size = .064f+.087f*(.5f+.5f*Sin(i*13.9f+yaw));
                var p = foot+q*new Vector3(.176f*i,0,.104f*Cos(i*8.6f));
                Rock(m,i%3==0?Ink.Salt:Ink.Slate,p,new Vector3(size,size*.73f,size*.84f),i*45);
                if(i%4==0) Tuft(m,p, .61f+.15f*Sin(i), i*73, true);
            }
        }
        Edge(new Vector3(-1.43f,.014f,-.46f),6,-90);
        Edge(new Vector3(1.43f,.014f,-.45f),6,-90);
        Edge(new Vector3(-1.07f,.014f,3.86f),15,0);
        Edge(new Vector3(-1.06f,.014f,2.99f),5,-90);
        Edge(new Vector3(-3.55f,.014f,1.9f),5,0);
        Edge(new Vector3(-3.63f,.014f,2.05f),9,-90);
        Edge(new Vector3(-3.54f,.014f,3.64f),5,0);
        for(int i=0; i<3; i++)
        {
            var root = new Vector3(-.81f+.046f*i,3.80f,.54f+.4f*i);
            Rock(m,Ink.Vein,root,new Vector3(.31f,.17f,.36f),i*37);
            Tuft(m,root,1.42f,40*i,false);
        }
        Tuft(m,new Vector3(.96f,4.12f,2.82f),1.34f,22,true);
        Tuft(m,new Vector3(-3.25f,2.73f,2.97f),.97f,64,true);
        Cups(m,new Vector3(-1.19f,3.76f,-.32f),.46f);
        Cups(m,new Vector3(.99f,1.23f,-.785f),.34f);
        Cups(m,new Vector3(-1.28f,0,-.77f),.31f);
        Tuft(m,new Vector3(-1.39f,3.43f,1.4f),1.18f,21,true);
        Tuft(m,new Vector3(-1.29f,.52f,.45f),1.12f,51,true);
        Tuft(m,new Vector3(-.84f,.72f,3.97f),1.37f,11,true);
        Tuft(m,new Vector3(-3.64f,.63f,3.4f),1.02f,154,false);
        var mesh = m.Finish("Cave");
        var filter = den.GetComponent<MeshFilter>();
        var last = filter.sharedMesh;
        filter.sharedMesh = save ? Save(mesh,".asset") : mesh;
        if(!save && last && !AssetDatabase.Contains(last)) Object.Destroy(last);
        den.GetComponent<MeshRenderer>().sharedMaterial = paint;
        if(save) AssetDatabase.SaveAssetIfDirty(filter.sharedMesh);
        return $"{used} boxes, {filter.sharedMesh.vertexCount} vertices, {filter.sharedMesh.triangles.Length/3} triangles";
    }

    // One uninterrupted crown leaf. The firm centre matches the convex sole.
    // The thin scalloped rim curls outside the paths used for landing.
    const float BladeX = 1.94f, BladeZ = 2.30f;
    static Mesh LeafHull()
    {
        var shape = new Shape();
        shape.Skin(Ink.Deep,3,40,(a,t) => {
            float r = t==0 || t==1 ? 0 : t<.5f ? 1f : .965f;
            return new Vector3(BladeX*r*Cos(a),t<.5f ? -.23f : 0,BladeZ*r*Sin(a));
        });
        return shape.Finish("SpringHull");
    }

    static Mesh SpringBlade()
    {
        var m = new Shape();
        Vector3 Surface(float a, float r)
        {
            float rip = .4f*Cos(5*a)+.34f*Sin(7*a+.38f)+.23f*Cos(11*a);
            float notch = Pow(Max(0,Cos(a+1.57f)),62);
            float lip = Pow(r,8);
            float reach = r+lip*(.042f*rip-.078f*notch);
            float y = -.012f+.028f*r*r + lip*(.165f+.118f*rip+.038f*Cos(3*a)-.075f*notch);
            return new Vector3((BladeX+.1f)*reach*Cos(a),y,(BladeZ+.1f)*reach*Sin(a));
        }
        m.Skin(Ink.Deep,8,64,(a,t) => {
            var v = Surface(a,t);
            v.y-= .234f*(1-t*t)+.014f*t;
            return v;
        },false,(a,t)=>.24f+.33f*t);
        m.Skin(Ink.Kelp,16,96,(a,t) => Surface(a,1-t),false,
            (a,t)=>.31f+.48f*(1-t)+.094f*Cos(17*a+2*t)+.062f*Sin(39*a)*Sin(PI*t));
        // Roll the outer seam. The warm lip can be read from the ledge.
        m.Skin(Ink.Lime,4,96,(a,t) => {
            var p=Surface(a,1-.024f*t);
            p.y+=.018f*Sin(t*PI)-.015f*(1-t);
            return p;
        },false,(a,t)=>.29f+.6f*Sin(t*PI)+.12f*Sin(a*5));

        for(int i=0;i<19;++i)
        {
            float angle = 2*PI*i/19;
            float reach = .71f+.23f*(.5f+.5f*Cos(i*3.1f));
            m.Skin(i%3==0 ? Ink.Lime : Ink.Jade,10,6,(a,t) => {
                float theta = angle+.16f*Sin(t*PI);
                float w = Pow(Max(0,Sin(PI*t)),.56f)*(1.55f-t);
                var p=Surface(theta,.08f+t*reach);
                return p+new Vector3(-Sin(theta)*Cos(a)*.031f,Sin(a)*.016f+.005f,Cos(theta)*Cos(a)*.031f)*w;
            });
            if (i%2==0)
            {
                var point=Surface(angle,.78f);
                m.Drop(Ink.Cream,point,new Vector3(.041f,.022f,.041f),0,0,8);
                m.Drop(Ink.Lime,Surface(angle+.076f,.74f),new Vector3(.021f,.017f,.021f),0,0,8);
            }
        }
        m.Drop(Ink.Lime,new Vector3(0,-.013f,0),new Vector3(.244f,.042f,.208f));
        m.Drop(Ink.Cream,new Vector3(0,.021f,0),new Vector3(.11f,.021f,.092f));
        return m.Finish("SpringBlade");
    }

    static Mesh LeafBase()
    {
        var m=new Shape();
        // A single rosette lying close to the sand. Keep the centre clear
        // even at maximum compression.
        for(int i=0;i<28;i++)
        {
            float yaw=i*360f/28+3*Sin(i*13.4f);
            float a=yaw*Deg2Rad;
            var edge=new Vector3(BladeX*Sin(a),0,BladeZ*Cos(a));
            var root=edge*.72f-Vector3.up*.035f;
            m.Paddle(i%3==0 ? Ink.Deep : Ink.Jade,root,yaw,.94f+.2f*Sin(i*9),.064f,
                     .062f,.205f,false,8);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            var root=new Vector3(1.68f*sign,0,-1.34f*sign);
            for (int j=-3;j<=3;j++)
                m.Paddle(j%3==0?Ink.Lime:Ink.Kelp,root,sign*111+j*16,
                    .72f+.16f*Cos(j*2.7f),.31f+.22f*Sin(j*3),.20f,.128f,false,8);
            Cups(m,root+new Vector3(.1f*sign,0,-.1f*sign),sign<0?.45f:.55f);
            Tuft(m,root+new Vector3(.24f*sign,0,-.24f*sign),.78f,16,true);
        }
        return m.Finish("SpringRoot");
    }

    public static string BuildLeaves()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var paint=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Cove.mat");
            if (!paint) throw new InvalidOperationException("Run BakeCove.Build first");
            Transform Part(Transform parent,string name,Vector3 position)
            {
                var t=parent.Find(name);
                if(!t)
                {
                    t=new GameObject(name).transform;
                    t.SetParent(parent,false);
                }
                t.localPosition=position;
                return t;
            }
            T Ensure<T>(Transform t) where T:Component =>
                t.TryGetComponent<T>(out var v) ? v : t.gameObject.AddComponent<T>();
            void Art(Transform t,Mesh mesh)
            {
                var filter=Ensure<MeshFilter>(t);
                var renderer=Ensure<MeshRenderer>(t);
                filter.sharedMesh=mesh;
                renderer.sharedMaterial=paint;
            }
            var plant=Part(root.transform,"Crown spring",root.transform.Find("Salt Bay").localPosition+
                new Vector3(31.27f,.5f,-2.61f));
            var hull=Save(LeafHull(),".asset");
            var blade=Save(SpringBlade(),".asset");
            var baseMesh=Save(LeafBase(),".asset");
            Art(plant,baseMesh);
            using var run=new SerializedObject(root.GetComponent<NetworkForage>());
            // Migrate the original surface in place, retaining its local IDs
            // and authored SpringLeaf settings. Re-baking creates no duplicates.
            var former=plant.Find("Cliff leaf");
            if(former) former.name="Crown leaf";
            var obsolete=plant.Find("Shore leaf");
            if(obsolete) Object.DestroyImmediate(obsolete.gameObject);
            var t=Part(plant,"Crown leaf",Vector3.up*.206f);
            var rb=Ensure<Rigidbody>(t);
            rb.isKinematic=true;
            rb.useGravity=false;
            var shape=Ensure<MeshCollider>(t);
            shape.convex=true;
            shape.sharedMesh=hull;
            var leaf=Ensure<SpringLeaf>(t);
            var face=Part(t,"Blade",Vector3.zero);
            face.localRotation=Quaternion.identity;
            Art(face,blade);
            using var so=new SerializedObject(leaf);
            so.FindProperty("blade").objectReferenceValue=face;
            so.ApplyModifiedPropertiesWithoutUndo();
            run.FindProperty("crownLeaf").objectReferenceValue=leaf;
            run.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool ok);
            if(!ok) throw new InvalidOperationException("Failed to save "+Prefab);
            foreach(var mesh in new[]{baseMesh,blade,hull}) AssetDatabase.SaveAssetIfDirty(mesh);
            return $"Spring plant {baseMesh.vertexCount+blade.vertexCount} visible vertices, {hull.vertexCount} hull vertices";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // Reed stems and old sun-bleached culms. The cross bar folds with the
    // current, the upstream return folds inwards, both around the waterline.
    static Mesh ReedFan(bool side)
    {
        var m = new Shape();
        void Cane(Vector3 a, Vector3 b, float radius, Ink ink)
        {
            var q = Quaternion.FromToRotation(Vector3.up, b-a);
            m.Skin(ink, 6, 6, (angle,t) => {
                float r = radius * Min(1, Min(8*t, 8*(1-t))) * (1-.21f*t);
                return Vector3.Lerp(a,b,t) + q * new Vector3(r*Cos(angle),0,r*Sin(angle));
            }, true, (angle,t) => .18f+.66f*t+.08f*Cos(angle));
        }

        for (int i=0; i<10; i++)
        {
            float t = i/9f;
            float offset = .034f * Sin(i*7.9f);
            var p = side ? new Vector3(offset,0,-1.03f*t) : new Vector3(.66f*t,0,offset);
            float h = (side ? .54f-.24f*t : .94f-.39f*t) + .09f*Sin(4.3f*i);
            var tip = p + new Vector3(.095f*Cos(i*2.7f),h,.07f+offset*2);
            Cane(p-Vector3.up*.055f, tip, .035f, i%3==0 ? Ink.Jade : Ink.Sprout);
            m.Paddle(i%2==0?Ink.Kelp:Ink.Lime,p+Vector3.up*.04f, 131*i, .17f,h*.65f,.14f,.041f,false,6);
            if (i%3==1) m.Drop(Ink.Bark,tip,.037f*new Vector3(1,2.7f,1),-8,11,8);
        }
        if (side)
        {
            Cane(new Vector3(.01f,.14f,-1.1f),new Vector3(-.03f,.32f,.11f),.042f,Ink.Sprout);
        }
        else
        {
            // Pale crossed fibres mark the exposed fold on the sandbar side.
            Cane(new Vector3(-.32f,.015f,0),new Vector3(-.07f,1.28f,.04f),.084f,Ink.Sprout);
            Cane(new Vector3(-.42f,0,0),new Vector3(-.29f,.95f,.06f),.062f,Ink.Sprout);
            Cane(new Vector3(.14f,0,-.02f),new Vector3(-.41f,1.15f,-.04f),.068f,Ink.Cream);
            for (int k=-1; k<=1; k+=2)
            {
                Cane(new Vector3(-.47f,.83f,.086f*k),new Vector3(.80f,.35f,.078f*k),.056f,Ink.Cream);
                Cane(new Vector3(-.41f,.56f,.117f*k),new Vector3(.73f,.42f,.11f*k),.037f,Ink.Sprout);
            }
            for (int j=0; j<3; j++)
                m.Drop(j==1 ? Ink.Cream : Ink.Sprout,new Vector3(-.17f,.6f+.064f*j,0),
                    new Vector3(.223f,.049f,.141f), -15, 6, 10);
        }
        return m.Finish(side?"ReedReturn":"ReedFold");
    }

    public static string BuildPocket()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var paint = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Cove.mat");
            if (!paint) throw new InvalidOperationException("Run BakeCove.Build first");
            Transform Part(Transform parent,string name,Vector3 position,Mesh art)
            {
                var t=parent.Find(name);
                if (!t)
                {
                    t=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                    t.SetParent(parent,false);
                }
                t.localPosition=position;
                t.localRotation=Quaternion.identity;
                var mesh=Save(art,".asset");
                t.GetComponent<MeshFilter>().sharedMesh=mesh;
                t.GetComponent<MeshRenderer>().sharedMaterial=paint;
                AssetDatabase.SaveAssetIfDirty(mesh);
                return t;
            }
            var roots=new Shape();
            Tuft(roots,new Vector3(-.14f,.076f,.04f),1.2f,14,true);
            Tuft(roots,new Vector3(-.09f,.074f,-.17f),.9f,41,false);
            for(int i=0; i<6; i++)
            {
                float t=i/5f;
                roots.Drop(Ink.Deep,new Vector3(.65f*t,-.16f,.014f),new Vector3(.061f,.30f,.067f),6,9,8);
                roots.Drop(Ink.Kelp,new Vector3(.65f,-.15f,-1.02f*t),new Vector3(.052f,.22f,.054f),-8,3,8);
            }
            var site=Part(root.transform,"Reed pocket",root.transform.Find("Salt Bay").localPosition+
                new Vector3(-4.22f,-.6f,20.06f),roots.Finish("ReedStubs"));
            var cross=Part(site,"Dry fold",Vector3.zero,ReedFan(false));
            var lip=Part(site,"Green lip",Vector3.right*.65f,ReedFan(true));
            var boxes=site.GetComponents<BoxCollider>();
            void Box(int i,Vector3 centre,Vector3 size)
            {
                var box=i<boxes.Length ? boxes[i] : site.gameObject.AddComponent<BoxCollider>();
                box.center=centre;
                box.size=size;
            }
            Box(0,new Vector3(.37f,.16f,0),new Vector3(.71f,.94f,.16f));
            Box(1,new Vector3(.65f,.044f,-.54f),new Vector3(.13f,.75f,1.04f));
            Box(2,new Vector3(-.13f,.52f,0),new Vector3(.60f,1.19f,.24f));

            if (!site.TryGetComponent<AudioSource>(out var audio))
            {
                audio=site.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake=false;
                audio.spatialBlend=1;
                audio.minDistance=2;
                audio.maxDistance=16;
            }
            if (!site.TryGetComponent<ReedPocket>(out var pocket))
                pocket=site.gameObject.AddComponent<ReedPocket>();
            using var branch=new SerializedObject(root.GetComponentInChildren<HazelBranch>());
            using var so=new SerializedObject(pocket);
            so.FindProperty("crossbar").objectReferenceValue=cross;
            so.FindProperty("lip").objectReferenceValue=lip;
            so.FindProperty("reeds").objectReferenceValue=audio;
            foreach(string clip in new[]{"rustle","snap"})
                so.FindProperty(clip).objectReferenceValue=branch.FindProperty(clip).objectReferenceValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            using var run=new SerializedObject(root.GetComponent<NetworkForage>());
            run.FindProperty("reedPocket").objectReferenceValue=pocket;
            run.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool ok);
            if (!ok) throw new InvalidOperationException("Failed to save "+Prefab);
            return $"Reed pocket {site.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount)} vertices";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static string PreviewDen()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Preview requires Play Mode");
        var den = Object.FindFirstObjectByType<CollectorCrab>().transform.Find("Den/Cave");
        var result = Den(den,false);
        Physics.SyncTransforms();
        return result;
    }

    public static string BuildDen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var root = PrefabUtility.LoadPrefabContents(CrabPrefab);
        try
        {
            var home = root.transform.Find("Den");
            if (!home) throw new InvalidOperationException("Run BakeSaltBay.BuildCrab first");
            var den = home.Find("Cave");
            if (!den)
            {
                den = new GameObject("Cave",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                den.SetParent(home,false);
                den.localPosition = new Vector3(.04f,0f,1.2f);
            }
            var result = Den(den,true);
            PrefabUtility.SaveAsPrefabAsset(root,CrabPrefab,out bool ok);
            if (!ok) throw new InvalidOperationException("Failed to save "+CrabPrefab);
            return result;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static string Preview()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Preview requires Play Mode");
        var branch = Object.FindObjectsByType<HazelBranch>(FindObjectsSortMode.None).Single(b=>b.name==Arch && b.IsServer);
        return Dress(branch.transform,false);
    }

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var bush = root.GetComponentsInChildren<HazelBranch>(true).Single(h=>h.name==Arch).transform;
            var summary = Dress(bush,true);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool ok);
            if (!ok) throw new InvalidOperationException("Failed to save "+Prefab);
            foreach (var part in bush.GetComponentsInChildren<MeshFilter>(true))
                if (part.sharedMesh.name.StartsWith("Cove",StringComparison.Ordinal))
                    AssetDatabase.SaveAssetIfDirty(part.sharedMesh);
            var paint = bush.GetComponent<MeshRenderer>().sharedMaterial;
            AssetDatabase.SaveAssetIfDirty(paint.GetTexture("_BaseMap"));
            AssetDatabase.SaveAssetIfDirty(paint);
            return summary;
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
