// Editor authoring for the beach and approach platforms in NetworkPlayer.
// unity command script run --file Tools/BakeTide.cs --entry BakeTide.Build --project-path "$PWD"
// Preview only changes the running scene. Rebuild the textures with BakeTide.Bake.
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static class BakeTide
{
    const string Folder = "Assets/_Project/Models/SaltBay/";
    const string Beach = "BrineRun/Ground";
    const string LightName = "Arch reflected light";
    const int Size = 1024;
    static float Noise(float x, float y) => PerlinNoise(x + 54.41f, y + 32.87f) - .5f;
    static float Ease(float a, float b, float t) => SmoothStep(0,1,InverseLerp(a,b,t));
    static float Shade(float x,float z,float cx,float cz,float w,float h)
    {
        float a=(x-cx)/w, b=(z-cz)/h;
        return Max(0,1 - a*a - b*b);
    }

    // Static crevices only. Footfalls, loose nuts, shadows and tracks stay dynamic.
    static readonly Vector4[] Clusters = {
        new(-3.9f,3.55f,.87f,.82f), new(-5.28f,3.31f,1.04f,.78f),
        new(-1.91f,5.39f,1.04f,.7f), new(-6.87f,1.55f,.93f,1.69f),
        new(-6.85f,5.96f,.99f,1.78f), new(-5.14f,-2.14f,1.16f,1.37f),
        new(-4.64f,-5.43f,1.63f,1.21f)
    };

    static void Sand(Color32[] albedo, float[] height, Color edge)
    {
        var random = new System.Random(801);
        for(int j=0; j<Size; j++)
        for(int i=0; i<Size; i++)
        {
            float x=-7f+13f*(i+.5f)/Size, z=-6.5f+15f*(j+.5f)/Size;
            float drift=Noise(x*.51f,z*.34f), silt=Noise(x*1.6f,z*1.6f);
            float ripple=Noise(x*4.9f,z*4.9f), grit=Noise(x*18,z*18);
            float grain=(float)random.NextDouble()-.5f;
            float u=x+.34f*drift+.08f*silt, v=z+.36f*drift+.09f*silt;
            float pocket=0;
            foreach(var c in Clusters)
                pocket=Max(pocket,Shade(u,v,c.x,c.y,c.z,c.w));
            float roots=Shade(x,z,-3.9f,3.55f,.62f,.60f);
            float tide=Min(u+7,Min(v+6.5f,8.5f-v));
            float wet=Ease(2.56f,.03f,tide+.43f*silt+.13f*ripple+.07f*grit);
            float shore=Ease(2.5f,5.94f,x);
            float fade=Max(shore,Ease(6.7f,8.45f,z)*Ease(-.8f,1f,x));

            // Slightly raised seams left by receding water, broken up by dry patches.
            float band=Min(x+7,Min(z+6.5f,8.5f-z));
            float wave=.5f+.5f*Cos((band+.018f*ripple+.28f*drift+.055f*silt+.15f*Sin(z*1.6f+x))*23);
            float bank=Ease(5,1.4f,band)*Clamp01(.47f+2.25f*Noise(x*.73f,z*.62f));
            float ridges=bank*wave*wave*wave;
            float foam=Ease(.086f,.008f,Abs(tide+.11f*silt+.07f*ripple-.96f)) * Clamp01(.4f+grit+silt);
            float relief=.04f*drift+.026f*silt+.009f*ripple+.003f*grit+.001f*grain+.012f*ridges;
            int k=j*Size+i;
            height[k]=relief*(1-fade);
            float worn=.9f*drift+.37f*silt+.14f*ripple+.11f*grit+.053f*grain;
            var sand=Color.Lerp(new Color(.65f,.51f,.37f),new Color(.895f,.777f,.59f),.64f+worn);
            sand=Color.Lerp(sand,new Color(.43f,.40f,.35f),wet*.82f);
            sand=Color.Lerp(sand,new Color(.43f,.38f,.285f),pocket*.81f);
            float fleck=grain>.465f && grit>0 ? -.103f : grain<-.463f ? .063f : 0;
            sand*=1f+.107f*ridges+.13f*foam+.036f*grain+.043f*grit+fleck-.26f*roots;
            sand.a=1;
            albedo[k]=Color.Lerp(sand,edge,fade);
        }
    }

    static Texture2D SaveMap(Color32[] pixels, string name, bool normal)
    {
        string path=Folder+name+".png";
        var image=new Texture2D(Size,Size,TextureFormat.RGBA32,false,normal);
        image.SetPixels32(pixels);
        image.Apply();
        File.WriteAllBytes(path,image.EncodeToPNG());
        Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var settings=(TextureImporter)AssetImporter.GetAtPath(path);
        settings.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        settings.sRGBTexture=!normal;
        settings.wrapMode=TextureWrapMode.Clamp;
        settings.mipmapEnabled=true;
        settings.anisoLevel=4;
        settings.filterMode=FilterMode.Trilinear;
        settings.textureCompression=TextureImporterCompression.CompressedHQ;
        settings.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static string Bake()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode");
        var palette=new Texture2D(2,2);
        palette.LoadImage(File.ReadAllBytes("Assets/_Project/Models/BrineRun/Estuary.png"));
        var edge=palette.GetPixel(9*palette.width/16,5*palette.height/16);
        Object.DestroyImmediate(palette);
        var pixels=new Color32[Size*Size];
        var h=new float[pixels.Length];
        Sand(pixels,h,edge);
        var color=SaveMap(pixels,"CoveSand",false);
        for(int j=0; j<Size; j++)
        for(int i=0; i<Size; i++)
        {
            int k=j*Size+i;
            float dx=(h[k+(i==Size-1?0:1)]-h[k-(i==0?0:1)])*Size/26;
            float dz=(h[k+(j==Size-1?0:Size)]-h[k-(j==0?0:Size)])*Size/30;
            var n=new Vector3(-dx,-dz,1).normalized;
            pixels[k]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
        }
        var normal=SaveMap(pixels,"CoveSandNormal",true);
        const string path=Folder+"CoveSand.mat";
        var paint=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!paint)
        {
            paint=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="CoveSand"};
            AssetDatabase.CreateAsset(paint,path);
        }
        paint.SetTexture("_BaseMap",color);
        paint.SetTexture("_BumpMap",normal);
        paint.SetFloat("_BumpScale",.87f);
        paint.SetFloat("_Smoothness",.115f);
        BaseShaderGUI.SetMaterialKeywords(paint);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);
        return "Baked sand edge "+edge+" normal map "+paint.IsKeywordEnabled("_NORMALMAP");
    }

    static string Dress(bool preview)
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/_Project/Scenes/NetworkPlayer.unity" || Application.isPlaying!=preview || (!preview && scene.isDirty))
            throw new InvalidOperationException("Use NetworkPlayer, clean Edit Mode for Build and Play Mode for Preview.");
        var ground=GameObject.Find(Beach);
        var mesh=ground.GetComponent<MeshFilter>().sharedMesh;
        var renderer=ground.GetComponent<MeshRenderer>();
        var mats=renderer.sharedMaterials;
        if(mesh.subMeshCount!=2 || mesh.uv2.Length!=mesh.vertexCount || mats.Length!=2)
            throw new InvalidOperationException("Check the two ground materials and the surface tags before baking.");
        // Both the original quad and the graded approach use the sand tag.
        var tags=mesh.uv2;
        var sand=new Vector2(.5625f,.3125f);
        int slot=Enumerable.Range(0,2).Single(i=>mesh.GetTriangles(i).All(k=>tags[k]==sand));
        mats[slot]=AssetDatabase.LoadAssetAtPath<Material>(Folder+"CoveSand.mat");
        // The ground's original palette coordinates distinguish sand, rock and moss.
        // The other four meshes carry local grain coordinates in the same UV channel.
        var coast=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Models/BrineRun/Littoral.mat");
        mats[1-slot]=coast;
        if(!mats[slot] || !mats[1-slot])
            throw new InvalidOperationException("Check CoveSand and Littoral before dressing the trail.");
        foreach(var name in new[] {"Arch","Cradle","Waymarks","Shingle"})
        {
            var part=GameObject.Find("BrineRun/"+name).GetComponent<MeshRenderer>();
            part.sharedMaterial=coast;
            if(!preview) PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        }
        renderer.sharedMaterials=mats;
        if(!preview) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);

        // A grazing sea-side bounce for the fronds and creature rim. The main
        // directional light and its shadow map still cover the whole trail.
        var node=scene.GetRootGameObjects().SingleOrDefault(g=>g.name==LightName);
        if(!node) node=new GameObject(LightName,typeof(Light));
        var lamp=node.GetComponent<Light>();
        lamp.type=LightType.Spot;
        lamp.range=10.4f;
        lamp.shadows=LightShadows.None;
        lamp.spotAngle=84;
        lamp.innerSpotAngle=48;
        node.transform.position=new Vector3(-9.15f,3.98f,1.3f);
        node.transform.LookAt(new Vector3(-4f,1.12f,3.5f));
        lamp.color=new Color(1f,.84f,.60f);
        lamp.intensity=30;
        if(!preview)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save NetworkPlayer");
        }
        return string.Join(" / ",mats.Select(m=>m.name))+" "+lamp.intensity;
    }
    public static string Preview()=>Dress(true);
    public static string Build()=>Dress(false);
}
