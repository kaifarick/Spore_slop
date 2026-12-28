// Editor-only. Run from a clean NetworkPlayer scene, then run BakeOcean.Build for the surf.
// unity command --project-path "$PWD" script run --file Tools/BakeBrook.cs --entry BakeBrook.Build
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SporeSlop.NetworkPlay;
using static UnityEngine.Mathf;
using static SporeSlop.NetworkPlay.IslandBrook;
using Object = UnityEngine.Object;

public static class BakeBrook
{
    const string Folder = "Assets/_Project/Models/BrineRun/";
    const string Root = "Island shore";

    // Match the authored walks exactly along their seams. Leave the nest ledge
    // and both inner crossings open. Outside, alternate low spits with headlands.
    static float Bump(float x, float z, float cx, float cz, float rx, float rz)
        => Exp(-Pow((x-cx)/rx,2)-Pow((z-cz)/rz,2));

    // Sample the original channel for scatter decisions. A change to one bank
    // must not reroll the next clumps and distant solid rocks in the seed.
    static float PlantingMargin(float x,float z) =>
        Beach(z)>0 ? Width(z)-Abs(Abs(x-Centre(z))-Fork(z)) : Margin(x,z);

    static float Height(float x, float z, bool planting = false)
    {
        float noise = PerlinNoise(35+x*.28f, 19+z*.28f) - .5f;
        float north = Max(z-14.5f,0f);
        float east = Max(x-41 + Blend(4,5.25f,z),0f);
        float west = Max(-7-x,0f);
        float lead = Clamp01((x-6f)/4.5f)*.5f;
        float shelf = 3.65f + 1.56f*Sin(.45f*x+.4f)+1.29f*Cos(.29f*x)-noise;
        float n = Sqrt(north*north+east*east) / Max(1.6f,shelf);
        float hill = 1.22f*Bump(x,z,17.4f,17.85f,3.8f,2.4f)
                   + .94f*Bump(x,z,32,16.7f,3.6f,2.1f);
        float ridge = lead + Blend(0,1.3f,north)*(hill+.25f*noise) - 2.67f*Pow(n,1.68f);
        float south = Max(0,(x>=29 ? -6f : -6.5f)-z);
        float w = Sqrt(west*west+south*south)/(5.3f+1.57f*Sin(.66f*z)+noise);
        float beach = Blend(0,2,west)*(.29f*noise+.94f*Bump(x,z,-10f,-1,2.4f,3.1f))-2.06f*Pow(w,1.75f);

        float cape = Sqrt(Pow((x+4.4f)/10.8f,2)+Pow(Max(z-10,0)/14.9f,2));
        cape += noise*.054f + .035f*Cos(z*1.41f+x*.37f);
        float bluff = 1.72f*Bump(x,z,-11.15f,13,2.7f,3.5f)
                    + .88f*Bump(x,z,-.75f,14.4f,1.84f,2.85f)
                    + .32f*Bump(x,z,-5.45f,18.3f,1.16f,1.87f);
        float coast = .105f + bluff + noise*.34f - 2.43f*Pow(Max(0,cape),4.7f);
        float y = Lerp(beach,coast,Blend(7.5f,12,z));
        y = Lerp(y,ridge,Blend(-.78f,4.4f,x));
        if (x>=1 && z>=14.5f) y = Lerp(lead,y,Max(Blend(14.5f,16.2f,z),Blend(40,41,x)));
        if (x<1 && z<=14.5f && z>=8.5f) y *= Blend(1,-.38f,x);
        if (x<1 && z>14.5f) y *= Max(Blend(1,-.38f,x), Blend(14.5f,16.2f,z));
        if (x<1 && z>=8.5f) y *= Max(Blend(8.5f,9.5f,z),Blend(0,1.75f,west));
        if (z>8.5f && x<1 && x>-13)
        {
            float m = planting ? PlantingMargin(x,z) : Margin(x,z);
            float bed = planting && Beach(z)>0 && m<0
                ? Level(z)+.19f*Blend(0,-.77f,m) : Bed(x,z);
            float bank = Blend(-2.05f,-.41f,m);
            if (z<Source) bank *= Blend(8.5f,9.32f,z);
            // Taper to a curved line of surf on either side of the shallow outlet.
            if (z>21.5f)
            {
                float taper = Blend(22.45f,24.45f,z + .4f*Sin(x*2))*Blend(.28f,-1.13f,m);
                bed = Lerp(bed,Sea-.38f,taper);
            }
            y = Lerp(y,bed, bank);
        }
        // Low sand saddle and a shallow dry hollow behind it. The rounded
        // rim catches the stone without disabling gravity or constraining it.
        if (!planting && x > -2.75f && x < 2.25f && Beach(z)>0)
        {
            float dry = -Margin(x,z);
            float lip = .17f * Blend(0,.78f,dry);
            float hollow = .103f * Bump(x,z,-.36f,17.65f,.58f,.78f);
            float rim = .31f * Blend(-.12f,1.08f,x) + .11f * Blend(.4f,1.42f,Abs(z-17.65f));
            float sand = Level(z) + lip - hollow + rim;
            float amount = Beach(z) * Blend(.04f,.47f,dry) * Blend(2.25f,.89f,x);
            // Preserve the existing surf line down the far side of the bank.
            y = Lerp(y,sand,amount * Blend(Sea+.32f,Sea+.75f,y));
        }
        // Eastern crown descends to a sandy cove on its seaward side.
        if (x>=29 && z<14.5f)
        {
            float k = InverseLerp(4f,10f,z);
            float r = Sqrt(east*east+south*south);
            float reach = 6.61f+1.56f*Cos(.63f*z+.42f*x)+noise;
            float crown = Lerp(.5f,2.05f,Blend(34,35.9f,x));
            float apron = crown + Blend(0,2,r)*(.28f*noise-.72f) - 3.35f*Pow(r/reach,1.45f);
            y = Lerp(apron,ridge,k);
            if (z< -6f) y = Lerp(y,Sea-.42f,Blend(31.3f,29,x)*Blend(-6,-7.55f,z));
        }
        if (x< -7 && z< -6.5f) y = Lerp(y,Sea-.42f,Blend(-8.42f,-7,x)*Blend(-6.5f,-7.84f,z));
        if (!planting && z >= ClearingSlope.Join) y = ClearingSlope.Height(x,z,y);
        return Max(Sea-.42f,y);
    }

    static bool Outside(float x, float z)
    {
        if (x < -7) return true;
        if (x < 1) return z>8.5f;
        if (x>41 || (x>40 && z>4)) return true;
        return z>14.5f || (z< -6f && x>=29);
    }

    static float Greens(float x,float z,float y)
    {
        float high = Blend(-.83f,.21f,y);
        float edge = Blend(.08f,1.58f,Abs(z-8.5f)+Max(0,x-1));
        float patch = .45f + .67f*(PerlinNoise(x*.38f+3,z*.38f+5)-.5f);
        float turf = z>12 && x>1 ? .84f : .07f;
        return Clamp(high*(turf + patch)*edge,0,.96f);
    }

    sealed class Geometry
    {
        readonly List<Vector3> pos = new();
        readonly List<Vector2> uv = new(), bank = new();
        readonly List<int> indices = new();
        readonly Dictionary<Vector2,int> lookup = new();

        int Point(float x, float z, bool flow)
        {
            var key = new Vector2(x,z);
            if (lookup.TryGetValue(key,out var existing)) return existing;
            int id = pos.Count;
            lookup.Add(key,id);
            float y = flow ? Level(z) : Height(x,z);
            if (!float.IsFinite(y)) throw new InvalidDataException($"Invalid height at {x}, {z}");
            pos.Add(new Vector3(x,y,z));
            if (flow)
            {
                float offset = x-Centre(z);
                uv.Add(new Vector2(offset,offset-Sign(offset)*Fork(z)));
                bank.Add(new Vector2(Margin(x,z),Sign(offset)*Blend(13.45f,16.6f,z)));
            }
            else
            {
                float wet = 1-Blend(Sea+.10f,Sea+.54f,y);
                if (x<.5f && x>-12 && z>8.5f)
                    wet = Max(wet,Blend(-.55f,.34f,Margin(x,z)));
                uv.Add(new Vector2(18+Greens(x,z,y),wet));
            }
            return id;
        }

        public void Grid(bool flow)
        {
            float step = flow ? .125f : .25f;
            for (float z=flow?9:-16;z<(flow?24.5f:28);z+=step)
            for (float x=flow?-11:-18;x<(flow?1:52);x+=step)
            {
                float u = x+step*.5f, v = z+step*.5f;
                if (flow ? Margin(u,v)<-.16f : !Outside(u,v) || Height(u,v)<Sea-.32f) continue;
                int a = Point(x,z,flow), b = Point(x,z+step,flow);
                int c = Point(x+step,z+step,flow), d = Point(x+step,z,flow);
                Tri(a,b,c);
                Tri(a,c,d);
            }
        }

        void Tri(int a,int b,int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        public void Face(Vector3 a,Vector3 b,Vector3 c,float band,float tone, bool back=false)
        {
            int id = pos.Count;
            pos.Add(a); pos.Add(b); pos.Add(c);
            var pair = new Vector2(band+.25f,tone);
            uv.Add(pair); uv.Add(pair); uv.Add(pair);
            Tri(id,id+1,id+2);
            if (back) Face(b,a,c,band,tone*.86f);
        }

        public Mesh Save(string name)
        {
            string path = Folder+name+".asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!m)
            {
                m = new Mesh { name=name };
                AssetDatabase.CreateAsset(m,path);
            }
            m.Clear(false);
            m.indexFormat = pos.Count>65534 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(pos);
            m.SetUVs(0,uv);
            if (bank.Count>0) m.SetUVs(1,bank);
            m.SetTriangles(indices,0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    static readonly System.Random Seed = new(4181);
    static float Pick(float min=0,float max=1) => Lerp(min,max,(float)Seed.NextDouble());
    static Vector3 Radial(float r,float angle) => new Vector3(Cos(angle)*r,0,Sin(angle)*r);

    static void Clump(Geometry reeds,Vector3 centre,float size)
    {
        float green = Pick()<.36f ? 13 : 14;
        for (int i=0;i<9;i++)
        {
            float a = i*2.39f, l = size*Pick(.42f,1);
            var p = centre + Radial(size*Pick(0,.27f),a) - Vector3.up*.067f;
            var side = Radial(l*Pick(.046f,.109f),a+1.57f);
            var bend = Radial(l*Pick(.12f,.64f),a);
            var mid = p + bend*.22f + Vector3.up*(l*.62f);
            var tip = p + bend + Vector3.up*l;
            float tone = Pick(.58f,1.34f);
            reeds.Face(p-side,p+side,mid+side*.64f,green,tone*.62f,true);
            reeds.Face(p-side,mid+side*.64f,mid-side*.64f,green,tone*.75f,true);
            reeds.Face(mid-side*.64f,mid+side*.64f,tip,Pick()<.08f?11:green,tone,true);
        }
    }

    static void Rock(Geometry g,Vector3 p,float size)
    {
        int count = size>.3f ? 8 : 5;
        float start = Pick(0,6.28f);
        float h = size*Pick(.29f,.80f);
        float colour = Pick();
        int band = colour>.82f ? 4 : colour>.4f ? 3 : 2;
        Vector3 peak = p+new Vector3(.21f*size,h,-.14f*size);
        var baseRing = new Vector3[count];
        var rim = new Vector3[count];
        for (int i=0;i<count;i++)
        {
            var radial = Radial(size*Pick(.76f,1.18f),start+2*PI*i/count);
            radial.z *= .74f;
            baseRing[i] = p+radial-Vector3.up*(size*.51f);
            rim[i] = Vector3.Lerp(peak,p+radial,Pick(.52f,.87f))+Vector3.up*h*.36f;
        }
        for (int i=0;i<count;i++)
        {
            int k = (i+1)%count;
            g.Face(baseRing[i],rim[i],rim[k],band,.85f);
            g.Face(baseRing[i],rim[k],baseRing[k],band,.82f);
            g.Face(rim[i],peak,rim[k],band,Pick(.93f,1.21f));
        }
    }

    static void Garden(Geometry g,Geometry rocks)
    {
        for (int i=0;i<1250;i++)
        {
            float z = Pick(-11,24);
            float x = i<700 ? Pick(-14,1) : Pick(-14,47);
            if (!Outside(x,z)) continue;
            float m = z>8.5f ? PlantingMargin(x,z) : -10;
            float y = Height(x,z,true);
            if (y<Sea+.06f || m>-.08f || (z<10 && Abs(x+5)<1.9f)) continue;
            bool plant = Pick()<Greens(x,z,y) + (m>-.8f ? .38f : -.17f);
            var centre = new Vector3(x,Height(x,z),z);
            if (plant)
            {
                float size = Pick(.26f,.80f);
                for (int j=0;j<4;j++)
                {
                    var p = centre+Radial(Pick(0,.57f),Pick(0,6.28f));
                    if (!Outside(p.x,p.z) || (p.z>8.5f && PlantingMargin(p.x,p.z)>0)) continue;
                    p.y = Height(p.x,p.z);
                    Clump(g,p,size*Pick(.48f,1.05f));
                }
            }
            else if (Pick()<.54f)
            {
                float size = Pick(.04f,.32f);
                Rock(g,centre,size);
                Rock(g,centre+Radial(size,Pick(0,6.28f)),size*.5f);
            }
        }
        for (int i=0;i<165;i++)
        {
            float z = Pick(10,22), side = Pick()<.5f ? -1 : 1;
            float x = Centre(z)+side*(Fork(z)+Pick(-.85f,1.06f)*Width(z));
            Rock(g,new Vector3(x,Bed(x,z),z), Pick(.04f,.14f));
        }
        foreach(var p in new[]{new Vector2(-11.25f,13.4f),new Vector2(-.32f,11.3f),
            new Vector2(-10.6f,-.5f),new Vector2(17,17.1f),new Vector2(31,16.3f),new Vector2(43,1)})
        for(int i=0;i<6;i++)
        {
            var c = new Vector3(p.x,0,p.y)+Radial(i*.34f,i*2.39f);
            c.y = Height(c.x,c.z);
            Rock(rocks,c,1.44f-i*.17f);
        }
        // Breakwater on the seaward side of the hollow. Keep the uphill
        // approach clear for a player pushing the boulder back in.
        foreach (var p in new[] {new Vector3(.43f,1.04f,19.34f), new Vector3(-.49f,.65f,19.52f),
            new Vector3(1.09f,.63f,18.99f), new Vector3(.94f,.44f,19.84f)})
            Rock(rocks,new Vector3(p.x,Height(p.x,p.z)+.06f,p.z),p.y);
    }

    static GameObject Put(string name, Transform parent, Mesh mesh, Material material, bool solid)
    {
        var existing = parent ? parent.Find(name)?.gameObject : GameObject.Find(name);
        var go = existing ? existing : new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        if (go.transform.parent!=parent) go.transform.SetParent(parent,false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (solid)
        {
            if (!go.TryGetComponent(out MeshCollider col)) col = go.AddComponent<MeshCollider>();
            col.sharedMesh = null;
            col.sharedMesh = mesh;
        }
        return go;
    }

    // The sea stacks were scenery when these walks were cliffs. Give only
    // newly reachable stacks contact, leaving the old crossings unchanged.
    static void StackContacts(Transform parent)
    {
        var stacks = GameObject.Find("BrineRun/Stacks").GetComponent<MeshFilter>();
        var vertices = stacks.sharedMesh.vertices;
        var tris = stacks.sharedMesh.triangles;
        var geom = new Geometry();
        for (int i=0;i<vertices.Length;i++)
            vertices[i] = stacks.transform.TransformPoint(vertices[i]);
        for (int i=0;i<tris.Length;i+=3)
        {
            Vector3 a=vertices[tris[i]], b=vertices[tris[i+1]], c=vertices[tris[i+2]];
            Vector3 p=(a+b+c)/3;
            if (Max(a.y,Max(b.y,c.y))<Sea-.1f) continue;
            if (p.z>14.45f || p.x>40 || p.x< -6.9f || (p.x<1.6f && p.z>7.5f) ||
                (p.x>29 && p.z< -5.95f))
                geom.Face(a,b,c,0,1);
        }
        var t = parent.Find("Stack contacts");
        if (!t)
        {
            t = new GameObject("Stack contacts",typeof(MeshCollider)).transform;
            t.SetParent(parent,false);
        }
        var collider = t.GetComponent<MeshCollider>();
        collider.sharedMesh = null;
        collider.sharedMesh = geom.Save("StackContacts");
    }

    static void Link(Object target,string field,Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Reuse the shore's single decorative mesh. The collider is already
    // baked, so sample its finished faces for tufts and low pebbles.
    static void DressCrossings(Geometry garden, MeshCollider floor)
    {
        Vector3 Surface(float x,float z)
        {
            if (!floor.Raycast(new Ray(new Vector3(x,5,z),Vector3.down),out var hit,6))
                throw new InvalidDataException($"Missing crossing at {x}, {z}");
            return hit.point;
        }
        foreach (bool east in new[]{false,true})
        {
            for (int i=0;i<20;i++)
            {
                float z=3.12f+6.22f*(i+Pick(0,.7f))/20;
                float t=(z-3)/6.5f;
                float x=LowBank(east,t);
                float edge=Pick(.07f,.27f);
                Vector3 p=Surface(x+edge,z);
                if (i%3!=1) Clump(garden,p,Pick(.25f,.53f));
                if (i%3!=2) Rock(garden,p,Pick(.055f,.14f));
                if (east)
                {
                    p=Surface(Pick(27.5f,28.88f),z);
                    if (i%4!=3) Clump(garden,p,Pick(.33f,.60f));
                    if (i%3!=0) Rock(garden,p,Pick(.078f,.16f));
                }
                else if (i%4==0)
                    Clump(garden,Surface(12.88f,z),Pick(.25f,.41f));
            }
        }
    }

    static float LowBank(bool east,float t)
    {
        float arch=Sin(PI*t);
        float x=east ? Lerp(23.25f,24.38f,t)+.38f*arch : Lerp(9.80f,9f,t)+.88f*arch;
        return x+.105f*arch*Sin((3+6.5f*t)*3.4f);
    }

    // Build into Ground so rendering, traces and contacts see the same surface.
    // These are static land connections. Keep the two water pockets, the
    // exposed jump at X 16..18.6 and the playable shelf beneath it intact.
    static void Crossings(Transform ground, List<Vector3> vertices, List<Vector2> uv,
        List<Vector2> tags, List<int> indices)
    {
        var sand = new Vector2(.5625f,.3125f);
        var turf = new Vector2(.3125f,.1875f);
        var stone = new Vector2(.3125f,.0625f);
        int Add(Vector3 p, Vector2 paint, Vector2 surface)
        {
            int id = vertices.Count;
            vertices.Add(ground.InverseTransformPoint(p));
            uv.Add(paint);
            tags.Add(surface);
            return id;
        }
        void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        // Join the sloping high road at Z 3 to the north trail at Z 9.5.
        // Match the cross-fall at both ends. Two low shoulders leave a
        // worn, slightly hollow line that can be missed on a hard throw.
        void Ridge(bool east)
        {
            const int rows = 26, cols = 16;
            var left = new Vector3[rows+1];
            var right = new Vector3[rows+1];
            for (int j=0; j<=rows; j++)
            {
                float t = (float)j/rows, z = 3 + j*.25f;
                float arch = Sin(PI*t);
                float low = LowBank(east,t);
                // Fill to the existing lane. A thinner strip left a slot
                // between the walls narrower than the rolling stone.
                float high = east ? 29f : 13f;
                for (int i=0; i<=cols; i++)
                {
                    float v = (float)i/cols;
                    float x = Lerp(low,high,v);
                    float start = east ? 2-(x-23)*.25f : Min(2,(x-6)/3);
                    float end = Min(.5f,(x-6)/9);
                    // Ease the upper road's sideways tilt into a downhill run.
                    float line = east ? Lerp(.33f,.43f,t) : Lerp(.48f,.36f,t);
                    float spine = Lerp(low,high,line);
                    float shoulder = east ? 2-(spine-23)*.25f : (spine-6)/3;
                    start = Lerp(start,shoulder,Blend(3f,4.52f,z)*.94f);
                    float edge = Blend(.08f,east ? .31f : .49f,Abs(v-line));
                    float grade = Lerp(start,end,t);
                    float y = grade + arch*((east ? .11f : .125f)*edge - .052f);
                    if (east) y = Lerp(y,Lerp(2-(x-23)*.25f,.5f,t),Blend(.50f,1f,v));
                    float green = Clamp01(.06f+.54f*edge + .18f*t + .055f*Sin(2*x+z));
                    var p = new Vector3(x,y,z);
                    int k = Add(p,new Vector2(19+green,t),turf);
                    if (i==0) left[j] = p;
                    if (i==cols) right[j] = p;
                    if (i>0 && j>0) Quad(k-cols-2,k-1,k,k-cols-1);
                }
            }

            // Faceted banks reach below the water. Use separate normals at
            // the lip. The inside of the west ridge meets the original shelf.
            void Bank(Vector3[] rim, int sign)
            {
                for (int j=0;j<=rows;j++)
                {
                    var p = rim[j];
                    float width = sign>0 ? 0f : .14f+.1f*Sin(3.2f*p.z);
                    float tone = .77f+.12f*Sin(p.z*4.3f);
                    int k = Add(p,new Vector2(3.25f,tone),stone);
                    Add(p+new Vector3(sign*width,-.34f,0),new Vector2(3.25f,tone*.78f),stone);
                    Add(new Vector3(p.x+sign*width*1.6f,Sea-.42f,p.z),new Vector2(3.25f,.53f),stone);
                    if (j==0) continue;
                    for (int a=k-3; a<=k-2; a++)
                        if (sign<0) Quad(a,a+1,a+4,a+3);
                        else Quad(a,a+3,a+4,a+1);
                }
            }
            Bank(left,-1);
            if (!east) Bank(right,1);
        }

        // Replace the two original quads at the foot of the east incline.
        // A low tongue of sand ends just before the moving leaf. Keep the
        // land beneath its centre at the original 0.50 m, even at full bend.
        void Runout()
        {
            Vector3 Point(int i) => ground.TransformPoint(vertices[i]);
            int removed = 0;
            for (int i=indices.Count-3;i>=0;i-=3)
            {
                Vector3 a=Point(indices[i]), b=Point(indices[i+1]), c=Point(indices[i+2]);
                float x=(a.x+b.x+c.x)/3;
                if (x<=23f || x>=34f || Vector3.Cross(b-a,c-a).y<1f) continue;
                indices.RemoveRange(i,3);
                removed++;
            }
            if (removed!=4) throw new InvalidDataException("Check the two faces west of the crown.");
            var rows = new List<float> { -6f };
            for (int j=0;j<=12;j++) rows.Add(-3+j*.25f);
            rows.Add(3f);
            rows.Add(14.5f);
            foreach (bool east in new[]{false,true})
            {
                float[] xs = east ? new[]{29f,29.2f,29.35f,29.5f,29.65f,29.8f,30f,30.25f,30.5f,34f}
                                  : new[]{23f,26.5f,27f,27.5f,28f,28.5f,29f};
                var code = east ? turf : sand;
                int firstRow = east ? 0 : 1;
                for (int j=firstRow;j<rows.Count-(east?0:1);j++)
                for (int i=0;i<xs.Length;i++)
                {
                    float x=xs[i], z=rows[j];
                    float channel = Blend(-3,-2.34f,z)*Blend(-.36f,-1.14f,z);
                    float bed = .5f+.25f*Max(0,29-x);
                    // Track the west arc of the 1.94 x 2.30 m leaf at rest.
                    float dz = Clamp((z+2.61f)/2.30f,-.79f,.79f);
                    float rim = 31.27f-1.94f*Sqrt(1-dz*dz);
                    float nose = Lerp(1.125f,.738f,InverseLerp(26.5f,rim,x));
                    float y = Lerp(bed,Max(bed,nose),channel*Blend(rim+.36f,rim-.08f,x));
                    int k = Add(new Vector3(x,y,z),code,code);
                    if (i>0 && j>firstRow) Quad(k-xs.Length-1,k-1,k,k-xs.Length);
                }
            }
        }

        Runout();
        Ridge(false);
        Ridge(true);
    }

    // Retain the imported ground's scale and both UV sets.
    // Refine the original sand quad near the inlet. SandMarks reads
    // the constant UV2 surface tag from the very same faces as the renderer.
    static Mesh Clearing(Transform ground)
    {
        var source = AssetDatabase.LoadAllAssetsAtPath(Folder+"BrineRun.fbx").OfType<Mesh>()
            .Single(m => m.name=="Ground");
        if (source.subMeshCount!=2 || source.GetIndexCount(0)!=6)
            throw new InvalidDataException("Check the original sand quad on BrineRun/Ground.");
        var vertices = source.vertices.ToList();
        var uv = source.uv.ToList();
        var tags = source.uv2.ToList();
        var triangles = new List<int>();
        var seam = new List<float>();
        for (float x=-7; x<=-1.5f; x+=.25f) seam.Add(x);
        seam.Add(6);
        const float start = 4.25f, step = .25f;
        for (int j=0; j<=1+RoundToInt((ClearingSlope.Join-start)/step); ++j)
        {
            float z = j==0 ? -6.5f : start+(j-1)*step;
            for (int i=0; i<seam.Count; ++i)
            {
                float x = seam[i];
                int k = vertices.Count;
                vertices.Add(ground.InverseTransformPoint(new Vector3(x,ClearingSlope.Height(x,z),z)));
                uv.Add(new Vector2((x+7)/13, (z+6.5f)/15));
                tags.Add(tags[0]);
                if (i==0 || j==0) continue;
                int a = k-seam.Count-1;
                triangles.AddRange(new[] {a,k-1,k, a,k,a+1});
            }
        }
        var upper = source.GetTriangles(1).ToList();
        Crossings(ground,vertices,uv,tags,upper);
        const string path = Folder+"Clearing.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh {name="Clearing"};
            AssetDatabase.CreateAsset(mesh,path);
        }
        mesh.Clear(false);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetUVs(1,tags);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(triangles,0);
        mesh.SetTriangles(upper,1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var filter = ground.GetComponent<MeshFilter>();
        var shape = ground.GetComponent<MeshCollider>();
        if (filter.sharedMesh==mesh && shape.sharedMesh==mesh)
        {
            shape.sharedMesh = mesh;
            return mesh;
        }
        filter.sharedMesh = mesh;
        shape.sharedMesh = mesh;
        if (PrefabUtility.IsPartOfPrefabInstance(ground))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shape);
        }
        return mesh;
    }

    public static string BuildCrossings()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/_Project/Scenes/NetworkPlayer.unity" || scene.isDirty)
            throw new InvalidOperationException("Open a clean NetworkPlayer scene in Edit Mode.");
        var ground = GameObject.Find("BrineRun/Ground").transform;
        var filter = ground.GetComponent<MeshFilter>();
        var collider = ground.GetComponent<MeshCollider>();
        if (filter.sharedMesh!=collider.sharedMesh || filter.sharedMesh.name!="Clearing")
            throw new InvalidOperationException("Bind the approach mesh first.");
        var mesh = Clearing(ground);
        var garden = new Geometry();
        Garden(garden,new Geometry());
        DressCrossings(garden,collider);
        var banks = garden.Save("Banks");
        AssetDatabase.SaveAssetIfDirty(banks);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return $"{mesh.name}, {mesh.vertexCount} vertices, matches {collider.sharedMesh==mesh}";
    }

    // Only the two adjoining ground surfaces. Keep the existing water,
    // start positions, route, scenery and outlet untouched.
    public static string BuildApproach()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/_Project/Scenes/NetworkPlayer.unity" || scene.isDirty)
            throw new InvalidOperationException("Open a clean NetworkPlayer scene in Edit Mode.");
        var ground = GameObject.Find("BrineRun/Ground").transform;
        bool rebind = ground.GetComponent<MeshCollider>().sharedMesh.name!="Clearing"
            || ground.GetComponent<MeshFilter>().sharedMesh.name!="Clearing";
        var clearing = Clearing(ground);
        var shore = new Geometry();
        shore.Grid(false);
        var mesh = shore.Save("Headlands");
        var shape = GameObject.Find(Root).GetComponent<MeshCollider>();
        shape.sharedMesh = null;
        shape.sharedMesh = mesh;
        AssetDatabase.SaveAssetIfDirty(clearing);
        AssetDatabase.SaveAssetIfDirty(mesh);
        if (rebind || scene.isDirty)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        return $"Clearing {clearing.vertexCount}, headlands {mesh.vertexCount}";
    }

    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path!="Assets/_Project/Scenes/NetworkPlayer.unity" || scene.isDirty)
            throw new InvalidOperationException("Open a clean NetworkPlayer scene in Edit Mode.");
        var route = GameObject.Find("Player network").GetComponent<ForageRoute>();
        var land = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Littoral.mat");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"Brook.shader");
        if (!route || !land || !shader || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Missing route, shore material or brook shader.");
        var water = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Brook.mat");
        if (!water)
        {
            water = new Material(shader);
            AssetDatabase.CreateAsset(water,Folder+"Brook.mat");
        }
        water.SetTexture("_Chop",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Chop.png"));
        water.SetVector("_Stream",new Vector4(0,0,.38f,0));
        EditorUtility.SetDirty(water);
        var shore = new Geometry();
        shore.Grid(false);
        var surface = new Geometry();
        surface.Grid(true);
        var garden = new Geometry();
        var outcrops = new Geometry();
        Garden(garden,outcrops);
        var ground = GameObject.Find("BrineRun/Ground");
        Clearing(ground.transform);
        DressCrossings(garden,ground.GetComponent<MeshCollider>());
        var root = Put(Root,null,shore.Save("Headlands"),land,true);
        var stream = Put("Brook",root.transform,surface.Save("Channel"),water,false);
        var renderer = stream.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        Put("Reeds and gravel",root.transform,garden.Save("Banks"),land,false);
        Put("Outcrops",root.transform,outcrops.Save("Outcrops"),land,true);
        if (!root.TryGetComponent(out IslandBrook brook)) brook = root.AddComponent<IslandBrook>();
        StackContacts(root.transform);
        Link(route,"brook",brook);
        Link(brook,"water",renderer);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }
}
