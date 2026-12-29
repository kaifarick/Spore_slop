// Editor-only authoring source. From the project root run:
// unity command script run --file Tools/BakeSaltBay.cs --entry BakeSaltBay.Build --project-path "$PWD"
// BuildBranches updates the high fruit and branch sensors on the existing rosettes.
// BuildCones, BuildStone and BuildLog update only their props, markers and network registrations.
// Build updates the Salt Bay grove and links both existing prop prefabs.
// On a new map, follow Build with BakeCove.Build and BakeCove.BuildDen.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;
using SporeSlop.NetworkPlay;
using Object = UnityEngine.Object;
using static UnityEngine.Mathf;

public static class BakeSaltBay
{
    const string Root = "Assets/_Project/";
    const string Folder = Root + "Models/SaltBay/";
    const string Plant = Root + "Prefabs/NetworkForage.prefab";
    const string Crab = Root + "Prefabs/NetworkCrab.prefab";
    const string Grazer = Root + "Prefabs/NetworkBodun.prefab";
    const string Fruit = Root + "Prefabs/SaltNut.prefab";
    const string Log = Root + "Prefabs/Driftwood.prefab";
    const string Stone = Root + "Prefabs/SaltBoulder.prefab";
    const string Cone = Root + "Prefabs/SaltCone.prefab";
    static readonly Vector3 Source = new Vector3(37.4f, 2.52f, 0);
    static Material paint;
    static readonly string[] Colors = {
        "452534","76342b","a8472a","dc5530","ef793a","ffb648","ffd797","fff2cd",
        "092b38","144451","1d665e","439977","91be61","d5de76","f9fbdb","281b24",
        "603e41","83534b","ac7265","d29269","ebb37f","f8ce90","afc3b0","e4ddaa"
    };

    static T Asset<T>(T value, string name) where T : Object
    {
        string path = Folder + name;
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old) { AssetDatabase.CreateAsset(value, path); return value; }
        if(value is Mesh src && old is Mesh dst)
        {
            dst.Clear();
            dst.vertices=src.vertices;
            dst.normals=src.normals;
            dst.uv=src.uv;
            dst.triangles=src.triangles;
            dst.UploadMeshData(false);
        }
        else EditorUtility.CopySerialized(value, old);
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(value);
        return old;
    }

    // The existing props use the centre row. The lower half provides three
    // continuous colour ranges for the kernel, husk and exposed inner rim.
    const int Rows = 128;
    static Texture2D Palette()
    {
        var tex = new Texture2D(Colors.Length,Rows,TextureFormat.RGBA32,false) {
            name="Dune", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
        for(int i=0;i<Colors.Length;i++) {
            ColorUtility.TryParseHtmlString("#"+Colors[i],out Color shade);
            for(int j=0;j<Rows;j++) tex.SetPixel(i,j,shade);
        }
        void Ramp(int column, string bottom, string centre, string top)
        {
            ColorUtility.TryParseHtmlString("#"+bottom,out Color a);
            ColorUtility.TryParseHtmlString("#"+centre,out Color b);
            ColorUtility.TryParseHtmlString("#"+top,out Color c);
            for(int j=0;j<60;j++){
                float s=j/59f;
                tex.SetPixel(column,j,s<.5f ? Color.Lerp(a,b,s*2) : Color.Lerp(b,c,2*s-1));
            }
        }
        Ramp(3,"7a3217","c76023","eba94b");
        Ramp(1,"392225","733e28","b77741");
        Ramp(6,"965230","d98a43","ffe0a2");
        tex.Apply();
        return tex;
    }

    static void Paint()
    {
        var tex = Palette();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="Dune"};
        mat.SetTexture("_BaseMap",Asset(tex,"Dune.asset"));
        mat.SetFloat("_Smoothness",.19f);
        paint=Asset(mat,"Dune.mat");
    }

    // One static mesh per moving part. Each surface samples a palette swatch.
    sealed class Shape
    {
        readonly List<Vector3> v = new();
        readonly List<int> tris = new();
        readonly List<Vector2> uv = new();
        public void Skin(int tone,int rings,int sides,Func<float,float,Vector3> point,
                         Func<float,float,float> shade=null)
        {
            int offset=v.Count;
            for(int j=0;j<=rings;j++) for(int i=0;i<sides;i++)
            {
                float a0=(float)i/sides*2*PI, t=(float)j/rings;
                v.Add(point(a0,t));
                float y=shade==null?.5f:(.5f+59f*Clamp01(shade(a0,t)))/Rows;
                uv.Add(new Vector2((tone+.5f)/Colors.Length,y));
                if(j==rings) continue;
                int a=offset+j*sides+i, b=offset+j*sides+(i+1)%sides;
                tris.AddRange(new[]{a,a+sides,b,b,a+sides,b+sides});
            }
        }
        public void Bulb(int tone,Vector3 p,Vector3 size,float roll=0,float tilt=0,int n=12)
        {
            var q=Quaternion.Euler(tilt,0,roll);
            Skin(tone,n/2,n,(u,t)=>{
                float phi=(t-.5f)*PI;
                return p+q*Vector3.Scale(size,new Vector3(Cos(phi)*Cos(u),Sin(phi),Cos(phi)*Sin(u)))*.5f;
            });
        }
        public void Leaf(int tone,Vector3 p,float yaw,float h,float w,float bend)
        {
            var q=Quaternion.Euler(0,yaw,0);
            Skin(tone,8,8,(u,t)=>{
                float b=w*Pow(Max(0,Sin(PI*t)),.6f);
                return p+q*new Vector3(b*Cos(u),h*(1.55f*t-.55f*t*t),bend*t*t+b*.33f*Sin(u));
            });
        }
        public Mesh Save(string name)
        {
            var m=new Mesh {name=name};
            m.SetVertices(v);
            m.SetUVs(0,uv);
            m.SetTriangles(tris,0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return Asset(m,name+".asset");
        }
        public void Apply(Transform t,string name)
        {
            var filter=t.GetComponent<MeshFilter>();
            if(!filter) filter=t.gameObject.AddComponent<MeshFilter>();
            var renderer=t.GetComponent<MeshRenderer>();
            if(!renderer) renderer=t.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh=Save(name);
            renderer.sharedMaterial=paint;
        }
    }

    static Transform Child(Transform p,string name,Vector3 local=default)
    {
        var t=new GameObject(name).transform;
        t.SetParent(p,false);
        t.localPosition=local;
        return t;
    }

    static void Link(Component script,string field, Object obj)
    {
        var s=new SerializedObject(script);
        s.FindProperty(field).objectReferenceValue=obj;
        s.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Many(Component script,string field,params Transform[] items)
    {
        var s=new SerializedObject(script);
        var a=s.FindProperty(field);
        a.arraySize=items.Length;
        for(int i=0;i<items.Length;i++) a.GetArrayElementAtIndex(i).objectReferenceValue=items[i];
        s.ApplyModifiedPropertiesWithoutUndo();
    }

    static AudioClip Clip(string name) =>
        AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/SaltBay/"+name+".wav") ??
        throw new Exception("Missing sound "+name);

    static AudioSource Emitter(Transform t, float volume)
    {
        var a=t.gameObject.AddComponent<AudioSource>();
        a.playOnAwake=false;
        a.volume=volume;
        a.spatialBlend=.93f;
        a.rolloffMode=AudioRolloffMode.Linear;
        a.dopplerLevel=0;
        a.minDistance=2;
        a.maxDistance=19;
        return a;
    }

    static float Flute(float a,float t)
    {
        float u=a+.13f*t+.055f*Sin(3*a+1.6f*t);
        return .50f*Cos(8*u)+.12f*Cos(16*u)+.24f*Sin(3*a-2*t)+.14f*Sin(19*a+3*t);
    }

    // Corresponding edge on the fallen fruit and the bowl in the palms.
    static float Split(float a) => .022f*Sin(3*a+.32f)+.007f*Sin(8*a)+.006f*Sin(15*a);
    static void Husk(Shape m,bool empty)
    {
        float sh=empty ? .09f : -.038f;
        m.Skin(1,9,40,(a,t)=>{
            float r=(.203f+.011f*Flute(a,t))*Sin(t*PI*.5f);
            float y=sh-(empty?.212f:.173f)*Cos(t*PI*.5f);
            return new Vector3(r*Cos(a),y+Split(a)*t*t,r*Sin(a));
        },(a,t)=>.14f+.365f*t+.23f*Flute(a,t)+.078f*Sin(17*a+2*t));
        m.Skin(empty?6:1,3,40,(a,t)=>{
            float r=Lerp(.203f+.011f*Flute(a,1),.167f,t);
            return new Vector3(r*Cos(a),sh+Split(a)+(empty?.008f:.003f)*Sin(PI*t),r*Sin(a));
        },(a,t)=>.34f+.38f*Sin(PI*t)+.18f*Flute(a,1));
    }

    static Shape FruitBody()
    {
        var m=new Shape();
        Husk(m,false);
        m.Skin(3,19,40,(a,t)=>{
            float bulge=Sin(PI*Pow(t,.86f));
            float r=(.188f+.02f*Sin(PI*t)+.014f*Flute(a,1+t))*Cos(t*t*PI*.5f);
            r+=.009f*Sin(3*a+.72f)*bulge;
            float y=-.049f+.274f*t+.012f*Sin(a+1.31f)*bulge+Split(a)*(1-t);
            return new Vector3(.045f*t*t+r*Cos(a),y,r*Sin(a)-.018f*t);
        },(a,t)=>.34f+.38f*t+.15f*Flute(a,1+t)+.057f*Sin(4*a+5*t)-.29f*Pow(t,8)
                   +.07f*Sin(17*a+.73f*Sin(t*8))+.102f*Sin(67f*a+129f*t)*Cos(57f*t+42*a));
        // A short, dried style where the petals fell. Keep the highest point
        // close to the hull, even when a thrown nut rolls onto its tip.
        m.Skin(1,6,9,(a,t)=>{
            float r=.032f*(1-.64f*t);
            return new Vector3(.040f+.044f*t*t+r*Cos(a),.204f+.05f*t,-.018f+r*Sin(a));
        },(a,t)=>.58f+.16f*Sin(3*a)-.28f*t);
        m.Bulb(16,new Vector3(.084f,.254f,-.018f),new Vector3(.027f,.009f,.026f),0,0,8);
        return m;
    }

    static Shape EmptyShell()
    {
        var m=new Shape();
        Husk(m,true);
        m.Skin(6,8,40,(a,t)=>{
            float r=.167f*Cos(t*PI*.5f);
            return new Vector3(r*Cos(a),.09f-.162f*Sin(t*PI*.5f)+Split(a)*(1-t),r*Sin(a));
        },(a,t)=>.81f-.54f*t+.064f*Flute(a,1));
        return m;
    }

    // Rebake art only. Both branches and the network item share Ripe.asset.
    public static string BuildFruit()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Dune.asset");
        var palette=Palette();
        if(texture.height!=Rows) texture.Reinitialize(Colors.Length,Rows);
        texture.SetPixels32(palette.GetPixels32());
        texture.Apply();
        EditorUtility.SetDirty(texture);
        AssetDatabase.SaveAssetIfDirty(texture);
        Object.DestroyImmediate(palette);
        var ripe=FruitBody().Save("Ripe");
        var half=EmptyShell().Save("Hollow");
        AssetDatabase.SaveAssetIfDirty(ripe);
        AssetDatabase.SaveAssetIfDirty(half);
        return ripe.bounds+" / "+half.bounds;
    }

    static SaltNut BakeNut()
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/NetworkTestProp.prefab");
        var staging = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(source, staging);
        try {
            PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            obj.name="SaltNut";
            obj.transform.localScale=Vector3.one;
            Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
            var visual=obj.transform.Find("GripVisual");
            Object.DestroyImmediate(visual.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(visual.GetComponent<MeshFilter>());
            visual.localScale=Vector3.one;
            var hull=obj.AddComponent<MeshCollider>();
            hull.convex=true;
            var orb=new Shape();
            orb.Bulb(4,Vector3.zero,new Vector3(.45f,.40f,.45f),0,0,14);
            hull.sharedMesh=orb.Save("NutHull");
            var bowl=new Shape();
            bowl.Skin(1,6,16,(u,t)=>new Vector3(Cos(u)*.205f*Sin(t*PI*.52f),-.122f+.212f*t,Sin(u)*.205f*Sin(t*PI*.52f)));
            var prop=obj.GetComponent<Rigidbody>();
            prop.mass=.78f;
            prop.linearDamping=.28f;
            prop.angularDamping=2.65f;
            prop.constraints=RigidbodyConstraints.None;
            prop.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var whole=Child(visual,"Ripe");
            var half=Child(visual,"Half");
            FruitBody().Apply(whole,"Ripe");
            EmptyShell().Apply(half,"Hollow");
            half.gameObject.SetActive(false);
            var nut=obj.AddComponent<SaltNut>();
            Link(nut,"whole",whole.gameObject);
            Link(nut,"half",half.gameObject);
            Link(nut,"nutHull",hull.sharedMesh);
            Link(nut,"shellHull",bowl.Save("ShellHull"));
            Link(nut,"sound",Emitter(obj.transform,.49f));
            Link(nut,"crunch",Clip("Crack"));
            Link(nut,"knock",Clip("HalfShell"));
            Link(nut,"thud",Clip("Sand"));
            return PrefabUtility.SaveAsPrefabAsset(obj,Fruit).GetComponent<SaltNut>();
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(staging); }
    }
    static CrabDisplay Rig(Transform bay, Vector3 start)
    {
        var crab=Child(bay,"Collector",start);
        crab.localRotation=Quaternion.Euler(0,200,0);
        var rig=crab.gameObject.AddComponent<CrabDisplay>();
        var body=Child(crab,"Carapace",new Vector3(0,.27f,0));
        var chest=new Shape();
        chest.Bulb(2,Vector3.zero,new Vector3(.73f,.39f,.53f),0,0,10);
        chest.Bulb(3,new Vector3(0,.07f,-.04f),new Vector3(.71f,.31f,.50f),0,0,10);
        chest.Bulb(6,new Vector3(0,-.074f,.082f),new Vector3(.57f,.23f,.405f));
        chest.Bulb(15,new Vector3(.018f,-.057f,.283f),new Vector3(.053f,.069f,.022f),-12);
        chest.Apply(body,"Chest");
        var claws=new Transform[2];
        var eyes=new Transform[2];
        var legs=new Transform[6];
        for(int i=0;i<2;i++)
        {
            float s=i==0?-1:1;
            var eye=eyes[i]=Child(body,"Stalk"+i,new Vector3(.117f*s,.083f,.137f));
            var e=new Shape();
            e.Bulb(4,Vector3.up*.088f,new Vector3(.058f,.209f,.054f));
            e.Bulb(7,Vector3.up*.206f,new Vector3(.14f,.155f,.135f));
            e.Bulb(15,new Vector3(-s*.018f,.214f,.061f),new Vector3(.059f,.075f,.037f));
            e.Bulb(3,new Vector3(0,.255f,0),new Vector3(.149f,.080f,.14f));
            e.Apply(eye,"Stalk"+i);
            var claw=claws[i]=Child(body,"Pincer"+i,new Vector3(.42f*s,0,.17f));
            var c=new Shape();
            c.Bulb(2,new Vector3(-s*.094f,-.053f,-.061f),new Vector3(.29f,.119f,.175f),22*s);
            c.Bulb(3,Vector3.zero,new Vector3(.279f,.26f,.208f));
            c.Bulb(3,new Vector3(.058f*s,.09f,0),new Vector3(.13f,.241f,.17f),-s*14);
            c.Bulb(4,new Vector3(-.084f*s,.077f,.03f),new Vector3(.118f,.163f,.13f),s*24);
            c.Apply(claw,"Pincer"+i);
            for(int j=0;j<3;j++)
            {
                var leg=legs[3*i+j]=Child(body,"Leg"+i+j,new Vector3(s*.23f,-.061f,(j-1)*.142f));
                var l=new Shape();
                l.Bulb(2,new Vector3(s*.109f,-.021f,0),new Vector3(.295f,.085f,.096f),-s*10,0,8);
                l.Bulb(3,new Vector3(s*.253f,-.126f,0),new Vector3(.085f,.221f,.094f),-s*24,0,8);
                l.Apply(leg,"Foot"+i);
            }
        }
        Link(rig,"torso",body);
        Link(rig,"voice",Emitter(crab,.82f));
        Link(rig,"clicks",Clip("Claws"));
        Many(rig,"eyes",eyes);
        Many(rig,"claws",claws);
        Many(rig,"legs",legs);
        return rig;
    }

    static Transform Rosette(Transform p,string name,Vector3 position)
    {
        var bush=Child(p,name,position);
        var leaves=new Shape();
        for(int i=0;i<11;i++)
            leaves.Leaf(9+i%3,Vector3.zero,32.73f*i,.38f+.23f*Sin(i*3.4f),.205f,.73f);
        for(int i=0;i<7;i++)
            leaves.Leaf(10+i%3,new Vector3(0,.05f,-.05f),51.43f*i,.51f+.13f*Cos(i*2.7f),.163f,.42f);
        for(int i=0;i<3;i++)
            leaves.Bulb(12,new Vector3((i-1)*.22f,.48f+.12f*(i%2),-.19f),new Vector3(.22f,.25f,.19f));
        leaves.Apply(bush,"Rosette");
        return Child(bush,"Shoot",new Vector3(0,.72f,.36f));
    }

    static void ConeSites(GameObject root, Transform bay)
    {
        var points = new[] {new Vector3(.8f,.42f,4.8f), new Vector3(.67f,.42f,5.75f),
                            new Vector3(1.75f,.42f,4.67f)};
        var run=root.GetComponent<NetworkForage>();
        Link(run,"conePrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Cone).GetComponent<SaltCone>());
        Many(run,"coneStarts",points.Select((p,i)=>{
            var marker=bay.Find("Cone "+i);
            return marker ? marker : Child(bay,"Cone "+i,p);
        }).ToArray());
    }

    static void ConeModel(GameObject obj)
    {
        obj.name="SaltCone";
        obj.transform.localScale=Vector3.one;
        Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
        var visual=obj.transform.Find("GripVisual");
        Object.DestroyImmediate(visual.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(visual.GetComponent<MeshFilter>());
        visual.localScale=Vector3.one;
        // A broad flat foot for standing and a thinner neck that tumbles.
        var hull=obj.AddComponent<MeshCollider>();
        hull.convex=true;
        var core=new Shape();
        float[] radii={0,.177f,.221f,.218f,.146f,.066f,0};
        float[] y={-.4f,-.4f,-.2f,.028f,.23f,.35f,.35f};
        for(int i=1;i<radii.Length;i++)
            core.Skin(i==2?2:1,1,12,(u,t)=>new Vector3(Cos(u)*Lerp(radii[i-1],radii[i],t),
                Lerp(y[i-1],y[i],t),Sin(u)*Lerp(radii[i-1],radii[i],t)));
        core.Apply(Child(visual,"Pod"),"ConeHull");
        hull.sharedMesh=visual.Find("Pod").GetComponent<MeshFilter>().sharedMesh;
        var scales=new Shape();
        float[] offsets={.179f,.19f,.164f,.105f};
        for(int row=0; row<offsets.Length; row++)
        for(int i=0;i<8;i++)
        {
            float a=45*i+22.5f*row;
            var q=Quaternion.Euler(0,a,0);
            float r=offsets[row];
            var p=q*new Vector3(0,-.35f+.152f*row,r);
            scales.Leaf(2+row+(i%3==0?1:0),p,a,.237f,.096f-.007f*row,.069f);
            if((i+row)%3==0) scales.Bulb(7,p+q*new Vector3(0,.15f,.05f),Vector3.one*.034f,0,0,6);
        }
        scales.Apply(Child(visual,"Scales"),"ConeScales");
        var crown=Child(visual,"Crown",new Vector3(0,.31f,0));
        var tuft=new Shape();
        for(int i=0;i<7;i++)
            tuft.Leaf(10+i%3,Vector3.zero,i*137f,i%2==0?.166f:.226f,.065f,i%2==0?.139f:.072f);
        tuft.Apply(crown,"ConeLeaves");
        var body=obj.GetComponent<Rigidbody>();
        body.mass=1.35f;
        body.linearDamping=.25f;
        body.angularDamping=.64f;
        body.constraints=RigidbodyConstraints.None;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var cone=obj.AddComponent<SaltCone>();
        var sound=Emitter(obj.transform,.8f);
        sound.clip=Clip("SeedRattle");
        Link(cone,"sound",sound);
        Link(cone,"crown",crown);
    }

    public static string BuildCones()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Root+"Scenes/NetworkPlayer.unity" || scene.isDirty || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open clean NetworkPlayer in Edit mode");
        paint=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/NetworkTestProp.prefab");
        var staging=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(source, staging);
            PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            ConeModel(obj);
            PrefabUtility.SaveAsPrefabAsset(obj,Cone);
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(staging); }
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            ConeSites(root,root.transform.Find("Salt Bay"));
            PrefabUtility.SaveAsPrefabAsset(root,Plant);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var cone=AssetDatabase.LoadAssetAtPath<GameObject>(Cone);
        // Persist Netcode's validated hash for this prefab instead of the source prop's hash.
        PrefabUtility.SavePrefabAsset(cone);
        var registry=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        if(!registry.PrefabList.Any(x=>x.Prefab==cone))
        {
            registry.Add(new NetworkPrefab{Prefab=cone});
            EditorUtility.SetDirty(registry);
        }
        AssetDatabase.SaveAssets();
        return "Cone hash "+new SerializedObject(cone.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").longValue+", scene dirty "+scene.isDirty;
    }

    static void LogSite(GameObject root, Transform bay)
    {
        var marker = bay.Find("Driftwood start");
        if (!marker) marker = Child(bay,"Driftwood start",new Vector3(2f,.31f,-3.65f));
        var run = root.GetComponent<NetworkForage>();
        Link(run,"logStart",marker);
        Link(run,"logPrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Log).GetComponent<SharedLog>());
    }

    // Stripped bark at both grips, narrow fluting down the length and growth rings.
    static void Timber(Transform root)
    {
        var wood = new Shape();
        float[] x = {-1.90f,-1.88f,-1.73f,-1.68f,-1.60f,-1.53f,-1.50f,-.89f,-.15f,.67f,1.49f,1.53f,1.6f,1.66f,1.72f,1.88f,1.9f};
        int[] tones = {19,17,20,19,17,16,1,1,1,1,16,17,19,20,17,19};
        Vector3 Bark(float a, int j)
        {
            float u = x[j];
            float edge = Clamp01((Abs(u)-1.45f)*3.2f);
            float r = .247f + .012f*Sin(7*a+.6f*u) + .008f*Sin(3*a-u) - edge*.023f;
            if (j==0 || j==x.Length-1) r = .208f;
            return new Vector3(u + (1f-edge)*.033f*Sin(5*a+j*.24f), -Cos(a)*r+.014f*Sin(u*3f), Sin(a)*r);
        }
        for(int i=0;i<tones.Length;i++)
            wood.Skin(tones[i],1,24,(a,t)=>Bark(a,i+(int)t),
                (a,t)=>.59f+.24f*Sin(10*a+.24f*(i+t))+.13f*Sin(3*a+.57f*(i+t)));
        float[] rings={.208f,.189f,.158f,.142f,.104f,.091f,.055f,.036f,0f};
        int[] cuts={17,20,18,21,19,20,18,19};
        foreach(int sign in new[]{-1,1})
        {
            for(int i=0;i<cuts.Length;i++)
                wood.Skin(cuts[i],1,24,(a,t)=>{
                    float r=Lerp(rings[i],rings[i+1],sign>0 ? t : 1f-t);
                    float offset=(.208f-r)*.09f;
                    return new Vector3(sign*(1.9f+offset*.32f),-Cos(a)*r+.014f*Sin(sign*5.7f)+offset,Sin(a)*r-offset);
                });
        }
        foreach(float side in new[]{-1f,1f})
        {
            var p=new Vector3(.65f*side,.17f,.09f*side);
            var tilt=Quaternion.Euler(38*side,0,side*-37);
            wood.Skin(16,3,12,(a,t)=>p+tilt*new Vector3(Cos(a)*(.146f-.071f*t),t*.24f,Sin(a)*(.146f-.071f*t)));
            wood.Skin(20,1,12,(a,t)=>p+tilt*new Vector3(Cos(a)*.075f*(1-t),.24f,Sin(a)*.075f*(1-t)));
        }
        wood.Apply(root,"Driftwood");
    }

    public static string BuildLog()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Root+"Scenes/NetworkPlayer.unity" || scene.isDirty || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open clean NetworkPlayer in Edit mode");
        paint = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var staging = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var obj = new GameObject("Driftwood");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj,staging);
        try
        {
            obj.AddComponent<NetworkObject>();
            var sync=obj.AddComponent<NetworkTransform>();
            sync.UseUnreliableDeltas=true;
            sync.PositionMaxInterpolationTime=sync.RotationMaxInterpolationTime=.035f;
            obj.AddComponent<BoxCollider>().size=new Vector3(3.8f,.48f,.48f);
            var body=obj.AddComponent<Rigidbody>();
            body.mass=23f;
            body.linearDamping=.49f;
            body.angularDamping=1.35f;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            obj.AddComponent<NetworkRigidbody>();
            obj.AddComponent<SharedLog>();
            Timber(obj.transform);
            PrefabUtility.SaveAsPrefabAsset(obj,Log);
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(staging); }
        var log=AssetDatabase.LoadAssetAtPath<GameObject>(Log);
        PrefabUtility.SavePrefabAsset(log);
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            LogSite(root,root.transform.Find("Salt Bay"));
            PrefabUtility.SaveAsPrefabAsset(root,Plant);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var registry=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        if(!registry.PrefabList.Any(x=>x.Prefab==log))
        {
            registry.Add(new NetworkPrefab{Prefab=log});
            EditorUtility.SetDirty(registry);
        }
        AssetDatabase.SaveAssets();
        return "Log hash "+new SerializedObject(log.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").longValue+", scene dirty "+scene.isDirty;
    }

    static void StoneSite(GameObject root, Transform bay)
    {
        var marker = bay.Find("Boulder start");
        if (!marker) marker = Child(bay,"Boulder start",new Vector3(-1.9f,.93f,2.1f));
        var run = root.GetComponent<NetworkForage>();
        Link(run,"stoneStart",marker);
        Link(run,"stonePrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Stone).GetComponent<RollingStone>());
    }

    // Bake just the stone, preserving the existing orchard, crab and their overrides.
    public static string BuildStone()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Root+"Scenes/NetworkPlayer.unity" || scene.isDirty || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open clean NetworkPlayer in Edit mode");
        paint = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var staging = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var obj = new GameObject("SaltBoulder");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(obj,staging);
        try
        {
            obj.AddComponent<NetworkObject>();
            obj.AddComponent<NetworkTransform>().UseUnreliableDeltas = true;
            obj.AddComponent<SphereCollider>().radius = .90f;
            var body = obj.AddComponent<Rigidbody>();
            body.mass = 42f;
            body.linearDamping = 1.24f;
            body.angularDamping = 1.31f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            obj.AddComponent<NetworkRigidbody>();
            obj.AddComponent<RollingStone>();
            var shell = new Shape();
            float[] cuts = {-1,-.38f,-.27f,-.22f,-.14f,.34f,.38f,1};
            int[] tones = {8,9,22,7,9,22,10};
            int[] bands = {4,1,1,1,3,1,4};
            // Shared wavy seams and an off-axis pale vein make angular speed legible.
            for(int i=0;i<tones.Length;i++)
                shell.Skin(tones[i],bands[i],22,(u,t)=>{
                    float v=Lerp(cuts[i],cuts[i+1],t);
                    float angle=v*PI*.5f+(1-v*v)*(.066f*Sin(3*u)+.033f*Cos(7*u+v));
                    float r=.905f+.015f*Cos(angle)*Sin(5*u+3*v)+.009f*Sin(8*angle);
                    return new Vector3(Cos(u)*Cos(angle),Sin(angle),Sin(u)*Cos(angle))*r;
                });
            for(int i=0;i<14;i++){
                var q=Quaternion.Euler(0,137.51f*i,0)*Quaternion.Euler(i%3==0?-48:3+i%5*2,0,0);
                var p=q*Vector3.forward*.896f;
                float d=i%4==0?.113f:.063f;
                shell.Bulb(i%4==0?23:8,p,Vector3.one*d,0,0,7);
                shell.Bulb(i%4==0?7:10,p+q*Vector3.right*d,Vector3.one*d*.53f,0,0,7);
            }
            var face=Child(obj.transform,"Tide lines");
            face.localRotation=Quaternion.Euler(24,16,-22);
            shell.Apply(face,"ReefBoulder");
            PrefabUtility.SaveAsPrefabAsset(obj,Stone);
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(staging); }
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            StoneSite(root,root.transform.Find("Salt Bay"));
            PrefabUtility.SaveAsPrefabAsset(root,Plant);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var stone=AssetDatabase.LoadAssetAtPath<GameObject>(Stone);
        var registry=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        if(!registry.PrefabList.Any(x=>x.Prefab==stone))
        {
            registry.Add(new NetworkPrefab{Prefab=stone});
            EditorUtility.SetDirty(registry);
        }
        AssetDatabase.SaveAssets();
        return "Boulder hash "+new SerializedObject(stone.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").longValue+", scene dirty "+scene.isDirty;
    }

    // Keep the arch-side study when rebuilding the shared orchard or branches.
    static void UseCoveArt(Transform bush,Transform stem,Transform crown)
    {
        if(bush.name!="Arch rosette") return;
        var cove=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Cove.mat");
        if(!cove) return;
        void SetArt(Transform part,string meshName)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+meshName+".asset");
            if(!mesh) throw new InvalidOperationException("Rebuild the shore with Tools/BakeCove.cs");
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial=cove;
        }
        SetArt(bush,"CoveShore");
        SetArt(stem,"CoveStem");
        SetArt(crown,"CoveCrown");
    }

    static void Branches(SaltOrchard orchard)
    {
        var s=new SerializedObject(orchard);
        var shoots=s.FindProperty("shoots");
        var branches=s.FindProperty("branches");
        branches.arraySize=shoots.arraySize;
        for(int i=0;i<shoots.arraySize;i++)
        {
            var bush=((Transform)shoots.GetArrayElementAtIndex(i).objectReferenceValue).parent;
            var branch=bush.GetComponent<HazelBranch>();
            if(!branch)
            {
                branch=bush.gameObject.AddComponent<HazelBranch>();
                var touch=bush.GetComponent<CapsuleCollider>();
                touch.center=new Vector3(0,1.36f,0);
                touch.radius=.47f;
                touch.height=2.72f;
                touch.isTrigger=true;
                Link(branch,"leaves",Emitter(bush,.62f));
            }

            // Preserve the rosette, the low shoot and any authored physics tuning.
            var stem=bush.Find("Bent stem");
            if(stem==null) stem=Child(bush,"Bent stem",new Vector3(0,.15f,0));
            var wood=new Shape();
            wood.Skin(17,12,9,(a,t)=>{
                float width=.095f+.085f*(1-t)+.014f*Cos(t*PI*6);
                return new Vector3(width*Cos(a)+.11f*Sin(t*PI*2),1.81f*t,width*Sin(a)-.17f*t);
            });
            for(int j=0;j<6;j++)
                wood.Leaf(9+j%3,new Vector3(.06f,.22f,-.08f),j*61,.8f+.17f*Sin(j),.17f,.49f);
            wood.Bulb(11,new Vector3(.1f,.55f,-.055f),new Vector3(.35f,.2f,.34f));
            wood.Bulb(10,new Vector3(-.085f,1.43f,-.13f),new Vector3(.34f,.19f,.32f));
            wood.Apply(stem,"HazelStem");
            var crown=stem.Find("Crown");
            if(!crown) crown=Child(stem,"Crown",new Vector3(0,1.77f,-.17f));
            var fan=new Shape();
            for(int j=0;j<10;j++)
            {
                float yaw=13+36*j;
                fan.Leaf(9+j%3,Vector3.zero,yaw,.35f+.19f*Sin(j*2.7f),.23f,.84f+.18f*Cos(j));
                if(j>1 && j<9)
                    fan.Leaf(11+j%2,new Vector3(0,.07f,-.02f),yaw+12,.57f+.26f*Cos(j*2.5f),.16f,.48f);
            }
            fan.Bulb(10,Vector3.zero,new Vector3(.45f,.48f,.47f));
            fan.Skin(12,7,7,(a,t)=>new Vector3(.06f*Cos(a),.73f*t,.47f*t*t+.06f*Sin(a)));
            for(int j=0;j<4;j++)
                fan.Leaf(12+j%2,new Vector3(0,.59f,.31f),j*90,.12f,.09f,.27f);
            fan.Apply(crown,"HazelFan");
            UseCoveArt(bush,stem,crown);
            var fruit=crown.Find("High nut");
            if(!fruit) fruit=Child(crown,"High nut",new Vector3(0,.81f,.46f));
            if(!fruit.GetComponent<MeshFilter>())
            {
                fruit.gameObject.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Ripe.asset");
                fruit.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
            }
            Link(branch,"stem",stem);
            Link(branch,"crown",crown);
            Link(branch,"fruit",fruit);
            Link(branch,"rustle",Clip("HazelLeaves"));
            Link(branch,"snap",Clip("HazelSnap"));
            branches.GetArrayElementAtIndex(i).objectReferenceValue=branch;
        }
        s.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string BuildBranches()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Root+"Scenes/NetworkPlayer.unity" || scene.isDirty || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open clean NetworkPlayer in Edit mode");
        AssetDatabase.Refresh();
        paint=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            Branches(root.GetComponent<SaltOrchard>());
            if(!PrefabUtility.SaveAsPrefabAsset(root,Plant)) throw new InvalidOperationException("Save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "Branches "+AssetDatabase.LoadAssetAtPath<GameObject>(Plant).GetComponentsInChildren<HazelBranch>().Length+
            " scene dirty "+scene.isDirty;
    }

    // Browsing patch faces the orchard. The player supplies the charge direction.
    public static string BuildBodun()
    {
        paint = AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var root = PrefabUtility.LoadPrefabContents(Grazer);
        try
        {
            Pasture(root);
            if(!PrefabUtility.SaveAsPrefabAsset(root,Grazer)) throw new InvalidOperationException("Bodun save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Grazer).GetComponentInChildren<BodunDisplay>().name;
    }

    static void Pasture(GameObject root)
    {
        var field=root.transform;
        var old=field.Find("Bodun");
        if(old) Object.DestroyImmediate(old.gameObject);
        var home=field.Find("Browsing patch");
        var body=Child(field,"Bodun");
        var driver=root.GetComponent<Bodun>();
        var display=body.gameObject.AddComponent<BodunDisplay>();
        Link(driver,"pasture",home);
        Link(driver,"animal",display);

        Link(display,"hooves",Emitter(body,.67f));
        Link(display,"scuff",Clip("Sand"));
        Link(display,"strike",Clip("HazelSnap"));

        var trunk=Child(body,"Withers",Vector3.up*.66f);
        var head=Child(trunk,"Brow",new Vector3(0,.15f,.46f));
        var tuft=Child(trunk,"Tail",new Vector3(0,.07f,-.58f));
        Link(display,"trunk",trunk);
        Link(display,"head",head);
        Link(display,"tuft",tuft);
        var hide=new Shape();
        hide.Bulb(9,Vector3.zero,new Vector3(.99f,.9f,1.43f),0,-5,20);
        hide.Bulb(10,new Vector3(0,.097f,.18f),new Vector3(1.077f,1f,1.14f),0,0,18);
        for(int j=-2;j<=2;j++)
            hide.Leaf(9,new Vector3(0,.38f,.16f*j),180,.19f+.095f*Cos(j),.105f,.215f);
        for(int i=-1;i<=1;i+=2){
            hide.Bulb(10,new Vector3(i*.36f,.035f,-.26f),new Vector3(.21f,.54f,.56f),i*14,-22);
            for(int j=0;j<3;j++)
                hide.Bulb(11,new Vector3(i*(.454f-.016f*j),.11f+.045f*Sin(4*j),-.17f-.073f*j),
                    new Vector3(.04f,.087f-.012f*j,.057f),0,-17);
        }
        hide.Apply(trunk,"BodunHide");
        var tail=new Shape();
        tail.Bulb(9,new Vector3(0,.087f,-.105f),new Vector3(.124f,.36f,.14f),0,-45);
        tail.Bulb(21,new Vector3(0,.225f,-.217f),new Vector3(.185f,.216f,.16f),0,-45);
        tail.Apply(tuft,"BodunTail");

        var face=new Shape();
        face.Bulb(9,Vector3.zero,new Vector3(.91f,.8f,.86f),0,0,20);
        face.Bulb(10,new Vector3(0,.105f,.05f),new Vector3(.93f,.66f,.84f),0,0,20);
        face.Bulb(21,new Vector3(0,-.16f,.294f),new Vector3(.695f,.373f,.46f),0,0,16);
        face.Bulb(16,new Vector3(0,-.12f,.474f),new Vector3(.465f,.24f,.206f),0,0,16);
        face.Bulb(15,new Vector3(0,-.261f,.471f),new Vector3(.135f,.018f,.024f));
        for(int i=-1;i<=1;i+=2)
        {
            int side=i;
            face.Bulb(15,new Vector3(i*.087f,-.119f,.57f),new Vector3(.041f,.076f,.025f),-24*i);
            face.Bulb(15,new Vector3(i*.22f,.062f,.402f),new Vector3(.093f,.107f,.091f));
            face.Bulb(7,new Vector3(i*.212f,.083f,.443f),new Vector3(.017f,.018f,.017f),0,0,8);
            // Tapered ridged ram horns, sweeping backwards then curling to a pale front tip.
            for(int strip=0;strip<8;strip++)
            {
                int band=strip;
                face.Skin(band<2?19:band<5?20:21,4,12,(a,u)=>{
                    float t=(band+u)/8f;
                    float angle=-.02f+4.71f*t;
                    float r=(.158f-.149f*t)*(.95f+.055f*Sin(PI*u));
                    float arc=.32f+r*Cos(a);
                    return new Vector3(side*(.398f+.264f*Sin(t*2.42f))-r*Sin(a),
                        .114f+arc*Sin(angle),-.105f+arc*Cos(angle)+.43f*t*t);
                });
            }
        }
        for(int i=-1;i<=1;i++) face.Leaf(9,new Vector3(i*.105f,.373f,.116f),i*19,.17f-.043f*Abs(i),.085f,.172f);
        face.Apply(head,"BodunBrow");

        var ears=new Transform[2];
        var legs=new Transform[4];
        var foot=new Shape();
        foot.Bulb(9,new Vector3(0,-.06f,0),new Vector3(.24f,.49f,.25f),0,5);
        foot.Bulb(17,new Vector3(0,-.278f,.014f),new Vector3(.178f,.206f,.196f));
        for(int i=-1;i<=1;i+=2)
            foot.Bulb(15,new Vector3(.053f*i,-.338f,.036f),new Vector3(.103f,.124f,.22f),0,-6,10);
        var hoof=foot.Save("BodunHoof");
        for(int j=0;j<4;j++){
            int side=j%2==0?-1:1;
            var leg=legs[j]=Child(body,"Hoof "+j,new Vector3(.265f*side,.39f,j<2?.35f:-.36f));
            leg.gameObject.AddComponent<MeshFilter>().sharedMesh=hoof;
            leg.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
            if(j>=2)continue;
            var ear=new Shape();
            ear.Bulb(10,new Vector3(side*.119f,0,0),new Vector3(.348f,.145f,.113f),side*13);
            ear.Bulb(18,new Vector3(side*.147f,0,.033f),new Vector3(.231f,.08f,.062f),side*13);
            ears[j]=Child(head,"Ear "+j,new Vector3(side*.41f,.019f,.035f));
            ear.Apply(ears[j],"BodunEar"+j);
        }
        Many(display,"legs",legs);
        Many(display,"ears",ears);
        var grit=Child(body,"Scuff");
        var sand=new Shape();
        for(int i=0;i<10;i++)
            sand.Bulb(i%2==0?20:21,new Vector3(.24f*Sin(i*13),.16f*Abs(Sin(i*3.7f)),-.04f*i),
                new Vector3(.048f,.051f,.073f),0,32,6);
        sand.Apply(grit,"BodunScuff");
        grit.localScale=Vector3.zero;
        Link(display,"grit",grit);
    }

    // The same layout feeds contact tests and the shader index of each rosette.
    public static string BuildReeds()
    {
        var root = PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            Reeds(root, root.transform.Find("Salt Bay"));
            if (!PrefabUtility.SaveAsPrefabAsset(root, Plant)) throw new InvalidOperationException("Forage save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Plant).GetComponent<ReedLanterns>().name;
    }

    static void Reeds(GameObject root, Transform bay)
    {
        var site = bay.Find("Reed lanterns");
        if (!site) site = Child(bay, "Reed lanterns");
        var lanterns = root.GetComponent<ReedLanterns>();
        if (!lanterns) lanterns = root.AddComponent<ReedLanterns>();
        var filter = site.GetComponent<MeshFilter>();
        if (!filter) filter = site.gameObject.AddComponent<MeshFilter>();
        var renderer = site.GetComponent<MeshRenderer>();
        if (!renderer) renderer = site.gameObject.AddComponent<MeshRenderer>();

        var geometry = new ReedBed();
        // Keep the spore at 11.9 / 11.3 clear and leave the stone path at Z 12 dry.
        for (int i = 0; i < 13; i++)
        {
            float x = 7.24f + i * .685f + .076f * Sin(2.93f * i);
            geometry.Grow(x, 10.41f + .144f * Sin(i * 1.77f), i % 4 != 2);
            if (i != 6 && i != 7)
                geometry.Grow(x + .14f + .16f * Cos(i * 2), 11.18f + .13f * Cos(i * 2.4f), i % 5 == 2);
        }
        var shader = Shader.Find("SporeSlop/Reed Lanterns");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Check the reed shader");
        renderer.sharedMaterial = Asset(new Material(shader) { name = "ReedLanterns" }, "ReedLanterns.mat");
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "ReedLanterns.asset");
        if (!mesh)
        {
            mesh = new Mesh { name = "ReedLanterns" };
            AssetDatabase.CreateAsset(mesh, Folder + "ReedLanterns.asset");
        }
        geometry.Apply(mesh);
        EditorUtility.SetDirty(mesh);
        filter.sharedMesh = mesh;
        var so = new SerializedObject(lanterns);
        so.FindProperty("bed").objectReferenceValue = renderer;
        var roots = so.FindProperty("roots");
        roots.arraySize = geometry.Roots.Count;
        for (int i = 0; i < roots.arraySize; i++)
            roots.GetArrayElementAtIndex(i).vector3Value = geometry.Roots[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    sealed class ReedBed
    {
        internal readonly List<Vector3> Roots = new();
        readonly List<Vector3> vertices = new(), spread = new();
        readonly List<Vector4> stems = new();
        readonly List<Color> shades = new();
        readonly List<int> triangles = new();
        readonly System.Random random = new(841);
        float phase;

        float Between(float a, float b) => Lerp(a, b, (float)random.NextDouble());
        static Vector3 Axis(float a) => new Vector3(Cos(a), 0, Sin(a));
        static float Ground(float x) => Min(.5f, (x - 6) / 9);

        void Vertex(Vector3 p, Color colour, float weight, float glow = 0, Vector3 delta = default)
        {
            vertices.Add(p);
            shades.Add(colour);
            stems.Add(new Vector4(Roots.Count - 1, weight, glow, phase));
            spread.Add(delta);
        }
        void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(c); triangles.Add(b);
            triangles.Add(b); triangles.Add(c); triangles.Add(d);
        }

        // Tapered, folded leaf with a lighter ridge and a curved tip.
        void Blade(Vector3 p, float angle, float height, float width, float lean, Color end, float glow = 0)
        {
            var axis = Axis(angle);
            var side = Axis(angle + PI * .5f);
            var dark = new Color(.022f, .059f, .055f);
            int start = vertices.Count;
            for (int i = 0; i <= 5; i++)
            {
                float t = i * .2f;
                float w = width * (.05f + Pow(Sin(t * 3.12f), .7f)) * (1 - .39f * t);
                var center = p + Vector3.up * (height * t - lean * .43f * Pow(t, 4))
                    + axis * (lean * t * t) + side * (.033f * t * Sin(t * PI));
                Color tint = Color.Lerp(dark, end, t);
                float bend = height * t * t;
                Vertex(center - side * w, tint * .72f, bend, glow * t);
                Vertex(center + axis * w * .58f, tint * 1.25f, bend, glow * t);
                Vertex(center + side * w, tint, bend, glow * t);
                if (i == 0) continue;
                int a = start + (i - 1) * 3;
                Quad(a, a+1, a+3, a+4);
                Quad(a+1, a+2, a+4, a+5);
            }
        }

        void Plume(Vector3 p, float angle, float h)
        {
            int start = vertices.Count;
            var wind = Axis(angle);
            for (int j = 0; j <= 7; ++j)
            {
                float t = j <= 4 ? .198f * j : .792f + (j-4)*.069f;
                float w = j == 5 ? .046f : j == 6 ? .033f : j == 7 ? .003f : .012f;
                var pos = p + wind * (.19f * t * t) + Vector3.up * (h * t);
                for (int k = 0; k < 5; ++k)
                {
                    Color tone = Color.Lerp(new Color(.029f,.083f,.076f), new Color(.48f,.44f,.24f),t*t);
                    if (j >= 5) tone = Color.Lerp(new Color(.37f,.21f,.09f),new Color(.84f,.72f,.41f),(j-5)*.5f);
                    Vertex(pos + w * Axis(k * PI * .4f),tone,h*t*t);
                    if (j == 0) continue;
                    int a = start + (j-1)*5;
                    Quad(a+k, a+(k+1)%5, a+5+k, a+5+(k+1)%5);
                }
            }
        }

        void Flower(Vector3 p, float size)
        {
            var baseTint = new Color(.015f,.046f,.06f);
            // Slender calyx reaching from below the soil into both petal poses.
            int stem = vertices.Count;
            for (int j=0; j<3; j++)
            for (int k=0; k<7; k++)
            {
                float radius = j == 1 ? .036f : .07f;
                var pos = p + size * (Axis(k * 2 * PI / 7) * radius + Vector3.up * (j * .087f - .04f));
                Vertex(pos, baseTint, j * .035f, j * .035f);
                if (j == 0) continue;
                int a = stem + (j-1)*7;
                Quad(a+k,a+(k+1)%7,a+7+k,a+7+(k+1)%7);
            }
            for (int petal = 0; petal < 7; ++petal)
            {
                float a = phase + petal * 2 * PI / 7;
                var outwards = Axis(a);
                var side = Axis(a + PI * .5f);
                int start = vertices.Count;
                float length = size * Between(.89f,1.08f);
                for (int j = 0; j <= 5; ++j)
                {
                    float t = j * .2f;
                    float curve = Sin(t * PI);
                    var closed = p + length * (Vector3.up * (.09f + .31f * t) + outwards * (.045f + .063f * curve));
                    var open = p + length * (Vector3.up * (.09f + .122f * t + .045f * Pow(t,5)) + outwards * (.034f + .303f * t));
                    var tint = Color.Lerp(baseTint,new Color(.095f,.316f,.278f),t);
                    if (j == 5) tint = new Color(.54f,.74f,.51f);
                    for (int k = -1; k <= 1; ++k)
                    {
                        float width = size * (.012f + .061f * curve);
                        var fold = k == 0 ? outwards * .019f * curve : Vector3.zero;
                        var pos = closed + side * (k * width) + fold;
                        var target = open + side * (k * width * 1.32f) + Vector3.up * (k == 0 ? .022f * curve : 0);
                        Vertex(pos, tint * (k == 0 ? 1.12f : .78f), .23f*t+.065f, .052f + (k == 0 ? .83f : .24f)*curve, target - pos);
                    }
                    if (j == 0) continue;
                    int n = start + (j-1)*3;
                    Quad(n,n+1,n+3,n+4);
                    Quad(n+1,n+2,n+4,n+5);
                }
            }
            int core = vertices.Count;
            for (int i=0; i<=4; i++)
            for (int k=0; k<9; k++)
            {
                float t = i * .25f;
                var dir = Axis(k * PI * 2 / 9);
                var center = p + size * Vector3.up * (.095f + .21f*t);
                Vertex(center + size * dir * (.003f + .081f * Sin(t*PI)),
                    new Color(.36f,.51f,.28f),.1f,1.28f,Vector3.up*.016f);
                if (i == 0) continue;
                int a = core + (i-1)*9;
                Quad(a+k,a+(k+1)%9,a+9+k,a+9+(k+1)%9);
            }
        }

        internal void Grow(float x, float z, bool tall)
        {
            if (Roots.Count >= ReedLanterns.Capacity) throw new InvalidOperationException("Reed bed too large");
            var p = new Vector3(x, Ground(x), z);
            Roots.Add(p);
            phase = -.93f*x + Between(-.7f,.7f);
            Flower(p, Between(.77f,1.14f));
            for (int j=0; j<14; ++j)
            {
                float a = phase + j * 2.4f;
                var basePoint = p + Axis(a) * Between(.035f,.255f);
                basePoint.y = Ground(basePoint.x) - .035f;
                float h = Between(.22f,.53f);
                Blade(basePoint,a,h,Between(.035f,.075f),Between(.13f,.37f),new Color(.096f,.203f,.156f),.083f);
            }
            for (int k=0; k<7; ++k)
                Blade(p - Vector3.up * .03f,phase+k*.8976f,.22f,.07f,.23f,new Color(.052f,.188f,.14f),.18f);
            if (!tall) return;
            for (int j=0; j<3; ++j)
            {
                var clump = p + new Vector3(Between(-.29f,.29f),0,Between(-.36f,-.2f));
                clump.y = Ground(clump.x) - .039f;
                float h = Between(.87f,1.72f);
                if (j != 1) Plume(clump, phase + j*1.63f,h);
                for (int k=0; k<7; ++k)
                {
                    var shade = Color.Lerp(new Color(.068f,.227f,.218f),new Color(.4f,.386f,.148f),Between(0,.69f));
                    Blade(clump,phase+2.4f*k,h*Between(.51f,.97f),Between(.028f,.062f),Between(.16f,.48f),shade);
                }
            }
        }

        internal void Apply(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(shades);
            mesh.SetUVs(0,stems);
            mesh.SetUVs(1,spread);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(2.4f,.4f,2.4f));
            mesh.bounds = bounds;
        }
    }

    // Rebuild this surface alone, preserving all authored orchard and animal settings.
    public static string BuildClay()
    {
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            Clay(root,root.transform.Find("Salt Bay"));
            if(!PrefabUtility.SaveAsPrefabAsset(root,Plant)) throw new InvalidOperationException("Forage save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Plant).GetComponentInChildren<WetClay>().name;
    }

    public static string BuildOutlet()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var clay=AssetDatabase.LoadAssetAtPath<GameObject>(Plant).GetComponentInChildren<WetClay>();
        var mesh=Asset(ClayBed(Source+clay.transform.position),"WetClay.asset");
        if (clay.GetComponent<MeshFilter>().sharedMesh!=mesh)
            throw new InvalidOperationException("Verify Wet clay mesh on NetworkForage");
        AssetDatabase.SaveAssetIfDirty(mesh);
        return $"Wet clay {mesh.vertexCount} vertices, origin {Source+clay.transform.position}";
    }

    static Mesh ClayBed(Vector3 origin)
    {
        // UVs follow the two banks. Leave small ridges of drying silt around
        // brighter glazed pools. All relief stays below the paw pads.
        const int nx=90, nz=20;
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var triangles=new List<int>();
        for(int i=0;i<=nx;i++) for(int j=0;j<=nz;j++)
        {
            float u=(float)i/nx,v=(float)j/nz,x=u*WetClay.Length;
            var section=WetClay.Section(x);
            float z=Lerp(section.x,section.y,v);
            int k=vertices.Count;
            float wave=PerlinNoise(x*1.35f+11,z*4+7);
            float y=.008f+.012f*wave+.004f*Sin(23*z+3*Sin(x*3))*wave;
            vertices.Add(new Vector3(x,y,z));
            uv.Add(new Vector2(u,v));
            if(i<nx&&j<nz)triangles.AddRange(new[]{k,k+1,k+nz+1,k+1,k+nz+2,k+nz+1});
        }
        // Follow the bend towards the brook. Sample the banks used by soles,
        // the stone and loose objects. The raised braid joins the first strip.
        const int rows=72, cols=16;
        for(int j=0;j<=rows;j++)
        {
            float u=(float)j/rows;
            float z=Lerp(ClearingSlope.Start,ClearingSlope.End,u);
            var edges=ClearingSlope.Section(z);
            for(int i=0;i<=cols;i++)
            {
                float v=(float)i/cols,x=Lerp(edges.x,edges.y,v);
                float ripple=PerlinNoise(x*5+27,z*2+9);
                float y=ClearingSlope.Height(x,z)+.013f+.008f*ripple+.014f*(1-IslandBrook.Blend(4,4.4f,z));
                int k=vertices.Count;
                vertices.Add(new Vector3(x,y,z)-origin);
                uv.Add(new Vector2(u,1-v));
                if(i<cols&&j<rows)triangles.AddRange(new[]{k,k+cols+1,k+1,k+1,k+cols+1,k+cols+2});
            }
        }
        var mesh=new Mesh{name="WetClay"};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void Clay(GameObject root,Transform bay)
    {
        var t=bay.Find("Wet clay");
        if(!t) t=Child(bay,"Wet clay",new Vector3(-3.65f,0,3.35f));
        var clay=t.GetComponent<WetClay>();
        if(!clay) clay=t.gameObject.AddComponent<WetClay>();
        Link(root.GetComponent<NetworkForage>(),"clay",clay);
        var friction=new PhysicsMaterial("SlickSilt") {
            dynamicFriction=.065f,staticFriction=.12f,frictionCombine=PhysicsMaterialCombine.Minimum };
        Link(clay,"sliding",Asset(friction,"SlickSilt.physicMaterial"));

        var filter=t.GetComponent<MeshFilter>();
        if(!filter) filter=t.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh=Asset(ClayBed(Source+t.position),"WetClay.asset");

        var glaze=new Texture2D(384,112,TextureFormat.RGBA32,true){name="WetClayGlaze",wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<glaze.width;i++) for(int j=0;j<glaze.height;j++)
        {
            float u=(i+.5f)/glaze.width,v=(j+.5f)/glaze.height,x=WetClay.Length*u;
            var section=WetClay.Section(x);
            float z=Lerp(section.x,section.y,v);
            float rim=Min(v,1-v)*(section.y-section.x);
            float ripple=PerlinNoise(x*1.7f+22,13+z*4.8f);
            float grain=PerlinNoise(x*11+16,z*17+31);
            float bed=PerlinNoise(3+x*.87f,6+z*1.38f);
            float wet=SmoothStep(0,1,(rim+.19f*ripple+.07f*grain-.113f)/.32f);
            float pool=SmoothStep(0,1,(bed+.23f*ripple-.61f)*8)*wet;
            var color=Color.Lerp(new Color(.77f,.55f,.39f),new Color(.49f,.284f,.215f),wet);
            color=Color.Lerp(color,new Color(.47f,.36f,.32f),pool);
            float streak=Pow(Clamp01(1-Abs(ripple-.36f)*19),3)*wet;
            color*=.81f+.25f*bed+.13f*grain+.2f*streak;
            color.a=.24f+.39f*wet+.25f*pool;
            glaze.SetPixel(i,j,color);
        }
        glaze.Apply();
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="WetClay"};
        mat.SetTexture("_BaseMap",Asset(glaze,"WetClayGlaze.asset"));
        mat.SetFloat("_SmoothnessTextureChannel",1);
        mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        mat.SetFloat("_Smoothness",.94f);
        var renderer=t.GetComponent<MeshRenderer>();
        if(!renderer) renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=Asset(mat,"WetClay.mat");
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Habitat(GameObject obj,SaltNut nut)
    {
        var old=obj.transform.Find("Salt Bay");
        if(old) Object.DestroyImmediate(old.gameObject);
        var bay=Child(obj.transform,"Salt Bay",-Source);
        StoneSite(obj,bay);
        LogSite(obj,bay);
        ConeSites(obj,bay);
        var orchard=obj.GetComponent<SaltOrchard>()??obj.AddComponent<SaltOrchard>();
        var wildlife=obj.GetComponent<ShoreReactions>();
        Link(wildlife,"crabPrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Crab).GetComponent<CollectorCrab>());
        Link(wildlife,"bodunPrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Grazer).GetComponent<Bodun>());
        Link(orchard,"prefab",nut);
        Link(orchard,"recovery",Child(bay,"Washed up",new Vector3(17.3f,.88f,2.7f)));
        Many(orchard,"shoots",
            Rosette(bay,"Arch rosette",new Vector3(-3.9f,-.035f,3.55f)),
            Rosette(bay,"Ridge rosette",new Vector3(22.35f,1.965f,-1.92f)));
        Branches(orchard);
        Clay(obj,bay);
        Reeds(obj,bay);
    }

    public static string BuildCrab()
    {
        paint=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Dune.mat");
        var root=PrefabUtility.LoadPrefabContents(Crab);
        try
        {
            Collector(root);
            if(!PrefabUtility.SaveAsPrefabAsset(root,Crab)) throw new InvalidOperationException("Crab save failed");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<GameObject>(Crab).GetComponentInChildren<CrabDisplay>().name;
    }

    static void Collector(GameObject obj)
    {
        var old=obj.transform.Find("Den");
        var den=old ? old.Find("Cave") : null;
        if(den) den.SetParent(obj.transform,false);
        if(old) Object.DestroyImmediate(old.gameObject);
        var display=obj.transform.Find("Collector");
        if(display) Object.DestroyImmediate(display.gameObject);
        var crab=obj.GetComponent<CollectorCrab>();
        var rig=Rig(obj.transform,Vector3.zero);
        Link(crab,"animal",rig);
        Link(crab,"carapace",ShellContact(rig.transform));
        var grip=obj.transform.Find("Crab grip");
        if(!grip)
        {
            grip=Child(obj.transform,"Crab grip");
            grip.localPosition=Vector3.up*.29f;
            var ball=grip.gameObject.AddComponent<SphereCollider>();
            ball.radius=.29f;
            ball.enabled=false;
            var rb=grip.gameObject.AddComponent<Rigidbody>();
            rb.mass=1.4f;
            rb.isKinematic=true;
            rb.constraints=RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var pose=Child(grip,"Grip pose");
            var prop=grip.gameObject.AddComponent<SporeSlop.Interaction.Grabbable>();
            grip.gameObject.AddComponent<NetworkGrabbable>();
            var nt=grip.gameObject.AddComponent<NetworkTransform>();
            nt.InLocalSpace=false;
            nt.SyncScaleX=nt.SyncScaleY=nt.SyncScaleZ=false;
            var handle=grip.gameObject.AddComponent<AnimalCarry>();
            Link(handle,"grip",pose);
            Link(prop,"visual",pose);
        }
        Link(crab,"handle",grip.GetComponent<AnimalCarry>());
        var entrance=Child(obj.transform,"Den");
        Link(crab,"entrance",entrance);
        Many(crab,"pile",Enumerable.Range(0,6).Select(i=>Child(entrance,"Cache"+i,
            new Vector3(-.77f+i%3*.55f,.205f,-.39f-i/3*.53f))).ToArray());
        var rock=Child(entrance,"Sounding rock",new Vector3(-1.94f,0,-5.9f));
        rock.localScale=new Vector3(2.57f,1,5.01f);
        Link(crab,"stone",rock);
        var basin=new Shape();
        basin.Bulb(18,new Vector3(0,-.012f,0),new Vector3(1.04f,.068f,1.11f),0,0,16);
        basin.Bulb(19,new Vector3(.004f,-.021f,-.012f),new Vector3(.92f,.093f,.975f),0,0,16);
        for(int i=0;i<7;i++) {
            float z=-.34f+i*.106f;
            basin.Bulb(20,new Vector3(.24f*Sin(25*z),.025f,z),new Vector3(.087f,.007f,.021f));
        }
        basin.Apply(rock,"SoundingRock");
        if(den) den.SetParent(entrance,false);
        else Debug.LogWarning("Add the crab shelter with BakeCove.BuildDen after the first habitat bake.");
    }

    static SphereCollider ShellContact(Transform rig)
    {
        var contact=Child(rig,"Shell contact");
        contact.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
        var rb=contact.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic=true;
        rb.useGravity=false;
        var shell=contact.gameObject.AddComponent<SphereCollider>();
        shell.center=Vector3.up*.33f;
        shell.radius=.35f;
        shell.enabled=false;
        return shell;
    }

    public static string Build()
    {
        AssetDatabase.Refresh();
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!=Root+"Scenes/NetworkPlayer.unity" || scene.isDirty || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open clean NetworkPlayer in Edit mode");
        if(!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root+"Models","SaltBay");
        Paint();
        var nut=BakeNut();
        BuildCrab();
        BuildBodun();
        var root=PrefabUtility.LoadPrefabContents(Plant);
        try
        {
            Habitat(root,nut);
            PrefabUtility.SaveAsPrefabAsset(root,Plant);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var registry=AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        if(!registry.PrefabList.Any(x=>x.Prefab==nut.gameObject))
        {
            registry.Add(new NetworkPrefab{Prefab=nut.gameObject});
            EditorUtility.SetDirty(registry);
        }
        AssetDatabase.SaveAssets();
        return "Built "+nut.name+" and habitat. Network hash "+new SerializedObject(nut.GetComponent<NetworkObject>()).FindProperty("GlobalObjectIdHash").longValue+", scene dirty "+scene.isDirty;
    }
}
