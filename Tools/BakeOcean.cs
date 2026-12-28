// Editor-only authoring for NetworkPlayer. Rebuild after moving cliffs or rotating the sun.
// unity command script run --file Tools/BakeOcean.cs --entry BakeOcean.Build --project-path "$PWD"
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static class BakeOcean
{
    const string Folder = "Assets/_Project/Models/BrineRun/";
    const int Size = 1024;
    const float Sea = SporeSlop.NetworkPlay.IslandBrook.Sea;
    const float Extent = 128f;
    static readonly Vector2 Origin = new Vector2(16, 0) - Vector2.one * (Extent / 2);

    static MeshFilter Surface(string path)
    {
        var obj = GameObject.Find(path);
        if (!obj || !obj.TryGetComponent<MeshFilter>(out var filter))
            throw new InvalidOperationException(path);
        return filter;
    }

    // A dense strip around the playspace, exponential spacing beyond the last breakers.
    static Mesh Swell(Transform tide)
    {
        const int half = 80, n = half * 2 + 1;
        float Axis(int i)
        {
            int k = Abs(i - half);
            float extra = Max(k - 54, 0);
            return Sign(i - half) * (k * .72f + extra * extra * .47f);
        }

        var vertices = new Vector3[n * n];
        var triangles = new int[(n - 1) * (n - 1) * 6];
        int t = 0;
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            int i = z * n + x;
            vertices[i] = tide.InverseTransformPoint(new Vector3(16 + Axis(x), Sea, Axis(z)));
            if (x == 0 || z == 0) continue;
            triangles[t++] = i - n - 1; triangles[t++] = i - 1; triangles[t++] = i - n;
            triangles[t++] = i - n; triangles[t++] = i - 1; triangles[t++] = i;
        }
        const string path = Folder + "Swell.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = "Swell" };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        var bounds = mesh.bounds;
        bounds.Expand(tide.InverseTransformVector(Vector3.up * .5f));
        mesh.bounds = bounds;
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Texture2D Map(string name, int size, Color32[] pixels, TextureWrapMode wrap)
    {
        var path = Folder + name + ".png";
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false, true);
        texture.SetPixels32(pixels);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.mipmapEnabled = true;
        importer.wrapMode = wrap;
        importer.filterMode = FilterMode.Trilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Intersect triangles with mean sea level for surf and project them along sunlight
    // for cool water in the lee of each island. One texture, no reflection camera.
    static Texture2D Shoals(Vector3 ray)
    {
        int count = Size * Size;
        var dist = Enumerable.Repeat(1000f, count).ToArray();
        var shade = new bool[count];
        Vector2 Pixel(Vector3 p) => (new Vector2(p.x,p.z) - Origin) * (Size / Extent) - Vector2.one * .5f;
        Vector2 Project(Vector3 p) => Pixel(p + ray * (Max(0, p.y - Sea) / -ray.y));
        float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        void Shadow(Vector2 a, Vector2 b, Vector2 c)
        {
            var low = Vector2.Min(a, Vector2.Min(b, c));
            var high = Vector2.Max(a, Vector2.Max(b, c));
            float det = Cross(b-a,c-a);
            if (Abs(det) < .001f) return;
            for (int y = Max(0,CeilToInt(low.y)); y <= Min(Size-1,high.y); y++)
            for (int x = Max(0,CeilToInt(low.x)); x <= Min(Size-1,high.x); x++)
            {
                var d = new Vector2(x, y) - a;
                float u = Cross(d,c-a) / det, v = Cross(b-a,d) / det;
                if (u >= 0 && v >= 0 && u + v <= 1) shade[y * Size + x] = true;
            }
        }

        foreach (var path in new[] {"BrineRun/Ground", "BrineRun/Stacks", "TideArch/Horizon", "Island shore"})
        {
            var f = Surface(path);
            var vertices = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
            var indices = f.sharedMesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                if (a.y < Sea && b.y < Sea && c.y < Sea) continue;
                Shadow(Project(a),Project(b),Project(c));
                if (a.y >= Sea && b.y >= Sea && c.y >= Sea) continue;
                // Put the vertex on its own side of the water plane first.
                if ((a.y < Sea) == (b.y < Sea)) (a,c) = (c,a);
                else if ((a.y < Sea) == (c.y < Sea)) (a,b) = (b,a);
                Vector2 start = Pixel(Vector3.Lerp(a,b,(Sea-a.y)/(b.y-a.y)));
                Vector2 end = Pixel(Vector3.Lerp(a,c,(Sea-a.y)/(c.y-a.y)));
                int steps = Max(1, CeilToInt(Vector2.Distance(start,end) * 2));
                for (int j = 0; j <= steps; j++)
                {
                    Vector2 p = Vector2.Lerp(start,end,j/(float)steps);
                    int x = RoundToInt(p.x), y = RoundToInt(p.y);
                    if (x >= 0 && x < Size && y >= 0 && y < Size) dist[y*Size+x] = 0;
                }
            }
        }

        // Chamfer distance in texels, with both diagonals in each sweep.
        foreach (int d in new[] {1,-1})
        for (int i = d == 1 ? 0 : count - 1; i >= 0 && i < count; i += d)
        {
            int x = i % Size, prev = i - Size * d;
            if (x-d >= 0 && x-d < Size) dist[i] = Min(dist[i],dist[i-d]+1);
            if (prev < 0 || prev >= count) continue;
            dist[i] = Min(dist[i],dist[prev]+1);
            if (x > 0) dist[i] = Min(dist[i],dist[prev-1]+1.4142f);
            if (x < Size-1) dist[i] = Min(dist[i],dist[prev+1]+1.4142f);
        }
        var pixels = new Color32[count];
        for (int i = 0; i < count; i++)
            pixels[i] = new Color(dist[i] * (Extent / Size / 10f),shade[i] ? 1 : 0,0);
        return Map("Shoals",Size,pixels,TextureWrapMode.Clamp);
    }

    // One periodic height field. RG stores signed slopes, B the original height.
    static Texture2D Chop()
    {
        const int n = 256;
        var height = new float[n*n];
        var pixels = new Color32[n*n];
        var random = new System.Random(814);
        for (int period = 8; period <= 128; period *= 2)
        {
            var knots = Enumerable.Range(0,period*period).Select(i=>(float)random.NextDouble()).ToArray();
            float Knot(int ix,int iy) => knots[(ix%period)+(iy%period)*period];
            for (int i = 0; i < height.Length; i++)
            {
                float x = i % n * period/(float)n, y = i/n * period/(float)n;
                int a = (int)x, b = (int)y;
                float u = SmoothStep(0,1,x-a), v = SmoothStep(0,1,y-b);
                height[i] += Lerp(Lerp(Knot(a,b),Knot(a+1,b),u),Lerp(Knot(a,b+1),Knot(a+1,b+1),u),v)*4.13f/period;
            }
        }
        float H(int x,int y) => height[(x+n)%n+(y+n)%n*n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
            pixels[y*n+x] = new Color(.5f+4*(H(x+1,y)-H(x-1,y)),.5f+4*(H(x,y+1)-H(x,y-1)),H(x,y));
        return Map("Chop",n,pixels,TextureWrapMode.Repeat);
    }

    static Material Paint(string name, Texture2D texture)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + name + ".shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException(name);
        string path = Folder + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.shader = shader;
        mat.SetTexture("_Chop",texture);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Override(Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        EditorUtility.SetDirty(target);
    }

    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/_Project/Scenes/NetworkPlayer.unity" || scene.isDirty)
            throw new InvalidOperationException("Open a clean NetworkPlayer scene in Edit Mode.");
        var tide = Surface("TideArch/Tide");
        var water = tide.GetComponent<MeshRenderer>();
        var offshore = Surface("TideArch/Horizon");
        var horizon = offshore.GetComponent<MeshRenderer>();
        var cliffs = Surface("BrineRun/Stacks").GetComponent<MeshRenderer>();
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        var direction = Quaternion.Euler(26, -29, 0);
        var chop = Chop();
        var cliffsMat = Paint("Strata",chop);
        var sky = Paint("SeaAir",chop);
        var sea = Paint("OpenWater",chop);
        var islands = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Offshore.fbx");
        offshore.sharedMesh = islands.GetComponentInChildren<MeshFilter>().sharedMesh;
        Override(offshore);
        sea.SetTexture("_Shoals",Shoals(direction * Vector3.forward));
        sea.SetVector("_Coast",new Vector4(Origin.x,Origin.y,1f/Extent,Sea));
        tide.sharedMesh = Swell(tide.transform);
        horizon.enabled = true;
        horizon.sharedMaterial = cliffsMat;
        horizon.shadowCastingMode = ShadowCastingMode.Off;
        cliffs.sharedMaterial = cliffsMat;
        water.sharedMaterial = sea;
        water.shadowCastingMode = ShadowCastingMode.Off;
        cliffs.shadowCastingMode = ShadowCastingMode.Off;
        Override(tide);
        Override(horizon);
        Override(cliffs);
        Override(water);

        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;
        sun.transform.rotation = direction;
        sun.color = new Color(1f,.865f,.687f);
        sun.intensity = 1.68f;
        sun.shadowStrength = .71f;
        RenderSettings.ambientSkyColor = new Color(.775f,.865f,.99f);
        RenderSettings.ambientEquatorColor = new Color(.706f,.744f,.804f);
        RenderSettings.ambientGroundColor = new Color(.55f,.45f,.388f);
        RenderSettings.fogColor = new Color(.72f,.81f,.82f);
        RenderSettings.fogDensity = .009f;
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
    }
}
