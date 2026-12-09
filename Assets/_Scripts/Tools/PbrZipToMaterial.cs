using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class PbrZipToMaterial : EditorWindow
{
    // ------------------------------------------------------------ settings
    const string KOut = "PbrZip.Out", KTx = "PbrZip.Tx", KTy = "PbrZip.Ty", KH = "PbrZip.H";
    static string OutFolder
    {
        get { return EditorPrefs.GetString(KOut, "Assets/Materials/PBR"); }
        set { EditorPrefs.SetString(KOut, value); }
    }
    static float TileX { get { return EditorPrefs.GetFloat(KTx, 1f); } set { EditorPrefs.SetFloat(KTx, value); } }
    static float TileY { get { return EditorPrefs.GetFloat(KTy, 1f); } set { EditorPrefs.SetFloat(KTy, value); } }
    static float HeightScale { get { return EditorPrefs.GetFloat(KH, 0.02f); } set { EditorPrefs.SetFloat(KH, value); } }

    // ------------------------------------------------------------ types
    enum Kind { None, Albedo, Normal, Roughness, Gloss, Metallic, AO, Height, ARM, Opacity, Emission }

    class Cand
    {
        public ZipArchiveEntry Entry;
        public Kind Kind;
        public int Res;
        public bool Dx;
        public string Ext;
    }

    static readonly string[] ImgExt = { ".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".bmp", ".exr" };
    static readonly string[] Noise =
    {
        "jpg", "jpeg", "png", "exr", "tga", "tif", "tiff", "bmp",
        "gl", "dx", "opengl", "directx", "map", "texture", "tex"
    };

    // ------------------------------------------------------------ window

    [SerializeField] bool showSettings;

    [MenuItem("Tools/PBR Zip to Material %#m")]
    static void Open()
    {
        var w = GetWindow<PbrZipToMaterial>(true, "PBR Zip", true);
        w.ApplySize();
        w.Show();
    }

    void OnEnable() { ApplySize(); }

    void ApplySize()
    {
        var s = new Vector2(240, showSettings ? 150 : 76);
        minSize = s;
        maxSize = s;
    }

    void OnGUI()
    {
        Rect r = GUILayoutUtility.GetRect(0, 44, GUILayout.ExpandWidth(true));
        GUI.Box(r, GUIContent.none);
        var st = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        GUI.Label(r, "Drop PBR .zip here", st);
        HandleDrop(r);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Browse...", EditorStyles.miniButtonLeft))
        {
            string p = EditorUtility.OpenFilePanel("Select PBR zip", "", "zip");
            if (!string.IsNullOrEmpty(p))
            {
                var list = new List<string> { p };
                EditorApplication.delayCall += () => ProcessMany(list);
            }
        }
        if (GUILayout.Button(showSettings ? "Hide" : "Settings", EditorStyles.miniButtonRight))
        {
            showSettings = !showSettings;
            ApplySize();
        }
        EditorGUILayout.EndHorizontal();

        if (!showSettings) return;

        EditorGUIUtility.labelWidth = 70;
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string o = EditorGUILayout.TextField("Output", OutFolder);
        if (EditorGUI.EndChangeCheck()) OutFolder = o;
        if (GUILayout.Button("...", GUILayout.Width(26))) PickFolder();
        EditorGUILayout.EndHorizontal();

        EditorGUI.BeginChangeCheck();
        Vector2 tile = EditorGUILayout.Vector2Field("Tiling", new Vector2(TileX, TileY));
        float hs = EditorGUILayout.Slider("Height", HeightScale, 0.005f, 0.08f);
        if (EditorGUI.EndChangeCheck()) { TileX = tile.x; TileY = tile.y; HeightScale = hs; }
    }

    void HandleDrop(Rect r)
    {
        Event e = Event.current;
        if ((e.type != EventType.DragUpdated && e.type != EventType.DragPerform) || !r.Contains(e.mousePosition)) return;

        var zips = DragAndDrop.paths.Where(IsZip).Select(ToFull).ToList();
        DragAndDrop.visualMode = zips.Count > 0 ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
        if (e.type == EventType.DragPerform && zips.Count > 0)
        {
            DragAndDrop.AcceptDrag();
            EditorApplication.delayCall += () => ProcessMany(zips);
        }
        e.Use();
    }

    static void PickFolder()
    {
        string p = EditorUtility.OpenFolderPanel("Output folder inside Assets", Application.dataPath, "");
        if (string.IsNullOrEmpty(p)) return;
        p = p.Replace('\\', '/');
        string dp = Application.dataPath.Replace('\\', '/');
        if (p.StartsWith(dp)) OutFolder = "Assets" + p.Substring(dp.Length);
        else EditorUtility.DisplayDialog("PBR Zip to Material", "The folder must be inside this project's Assets folder.", "OK");
    }

    // Right-click a .zip in the Project window
    [MenuItem("Assets/Create PBR Material From Zip", true)]
    static bool CtxValidate()
    {
        return Selection.objects.Any(o => IsZip(AssetDatabase.GetAssetPath(o)));
    }

    [MenuItem("Assets/Create PBR Material From Zip")]
    static void Ctx()
    {
        var zips = Selection.objects.Select(o => AssetDatabase.GetAssetPath(o)).Where(IsZip).Select(ToFull).ToList();
        EditorApplication.delayCall += () => ProcessMany(zips);
    }

    // ------------------------------------------------------------ helpers
    static bool IsZip(string p) { return !string.IsNullOrEmpty(p) && p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase); }

    static string ToFull(string p)
    {
        if (Path.IsPathRooted(p)) return p;
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", p));
    }

    static void Progress(string msg, float t)
    {
        EditorUtility.DisplayProgressBar("PBR Zip to Material", msg, Mathf.Clamp01(t));
    }

    // ------------------------------------------------------------ name / file classification
    static string CleanName(string file)
    {
        string n = Path.GetFileNameWithoutExtension(file);
        n = Regex.Replace(n, @"\.(blend|gltf|fbx|usd|usdz|mtlx|obj)$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"[_\- ]+\d+k([_\- ]?(jpg|jpeg|png|exr|tga|tif|tiff))?$", "", RegexOptions.IgnoreCase);
        n = Regex.Replace(n, @"[_\- ]+(jpg|jpeg|png|exr|tga|tif|tiff)([_\- ]?\d+k)?$", "", RegexOptions.IgnoreCase);
        foreach (char c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        n = Regex.Replace(n, @"\s+", "_").Trim('_', '.');
        return string.IsNullOrEmpty(n) ? "PBR_Material" : n;
    }

    static List<string> Tokenize(string s)
    {
        s = Regex.Replace(s, @"([a-z])([A-Z])", "$1 $2");
        s = Regex.Replace(s, @"([A-Z]+)([A-Z][a-z])", "$1 $2");
        return Regex.Split(s.ToLowerInvariant(), @"[^a-z0-9]+").Where(x => x.Length > 0).ToList();
    }

    static Kind TokenKind(string t)
    {
        switch (t)
        {
            case "emission": case "emissive": case "emit": return Kind.Emission;
            case "normal":
            case "nor":
            case "nrm":
            case "norm":
            case "nrml":
            case "normalgl":
            case "normaldx":
            case "norgl":
            case "nordx": return Kind.Normal;
            case "arm": case "orm": return Kind.ARM;
            case "opacity": case "alpha": case "transparency": case "cutout": return Kind.Opacity;
            case "roughness": case "rough": return Kind.Roughness;
            case "glossiness": case "gloss": case "smoothness": case "smooth": return Kind.Gloss;
            case "metallic": case "metalness": case "metal": case "met": return Kind.Metallic;
            case "ao": case "occlusion": case "occ": return Kind.AO;
            case "displacement": case "displace": case "disp": case "height": case "hgt": return Kind.Height;
            case "albedo":
            case "alb":
            case "basecolor":
            case "basecolour":
            case "diffuse":
            case "diff":
            case "color":
            case "colour":
            case "col": return Kind.Albedo;
        }
        return Kind.None;
    }

    static Kind Classify(string fileNoExt, out int res, out bool dx)
    {
        var t = Tokenize(fileNoExt);
        res = 0;
        foreach (var tok in t)
        {
            var m = Regex.Match(tok, @"^(\d+)k$");
            int v;
            if (m.Success && int.TryParse(m.Groups[1].Value, out v)) res = Math.Max(res, v);
        }
        dx = t.Contains("dx") || t.Contains("directx") || t.Contains("normaldx") || t.Contains("nordx");

        if (t.Any(x => x == "preview" || x == "thumb" || x == "thumbnail" || x == "sphere" || x == "icon" || x == "swatch"))
            return Kind.None;

        // content tokens = without resolution / format / gl / dx noise
        var c = t.Where(x => !Noise.Contains(x) && !Regex.IsMatch(x, @"^\d+(k|px)$")).ToList();
        if (c.Count == 0) return Kind.None;
        if (c.Count == 1) return TokenKind(c[0]);

        // the first token is usually the material name ("metal_plate_..."), so ignore it
        for (int i = 1; i < c.Count; i++) if (TokenKind(c[i]) == Kind.Emission) return Kind.Emission;
        for (int i = c.Count - 1; i >= 1; i--)
        {
            Kind k = TokenKind(c[i]);
            if (k != Kind.None) return k;
        }
        return Kind.None;
    }

    static int FormatRank(string ext, Kind k)
    {
        bool color = k == Kind.Albedo || k == Kind.Emission;
        switch (ext)
        {
            case ".exr": return color ? 1 : 6;
            case ".png": return color ? 6 : 5;
            case ".tif": case ".tiff": return color ? 5 : 4;
            case ".tga": return color ? 4 : 3;
            default: return color ? 2 : 1; // jpg, bmp
        }
    }

    static bool NeedsProcessing(Kind k, Cand c, Dictionary<Kind, Cand> ch)
    {
        switch (k)
        {
            case Kind.Albedo: return c.Ext == ".exr" || ch.ContainsKey(Kind.Opacity);
            case Kind.Normal: return c.Ext == ".exr" || c.Dx;
            case Kind.Emission: return c.Ext == ".exr";
            default: return true; // roughness / metal / ao / height / arm / opacity are baked
        }
    }

    // ------------------------------------------------------------ main pipeline
    static void ProcessMany(List<string> zips)
    {
        Material last = null;
        try
        {
            foreach (var z in zips)
            {
                try
                {
                    var m = ProcessZip(z);
                    if (m != null) last = m;
                }
                catch (Exception ex)
                {
                    Debug.LogError("[PBR Zip] " + Path.GetFileName(z) + " failed: " + ex);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        if (last != null)
        {
            Selection.activeObject = last;
            EditorGUIUtility.PingObject(last);
        }
    }

    static Material ProcessZip(string zipPath)
    {
        string outRoot = OutFolder.Replace('\\', '/').TrimEnd('/');
        if (!outRoot.StartsWith("Assets")) throw new Exception("Output folder must start with 'Assets'.");

        string baseName = CleanName(Path.GetFileName(zipPath));
        string folder = outRoot + "/" + baseName;
        string texFolder = folder + "/Textures";

        var chosen = new Dictionary<Kind, Cand>();
        var rawPath = new Dictionary<Kind, string>();
        var unknown = new List<string>();
        var toDelete = new List<string>();

        Progress("Reading " + Path.GetFileName(zipPath), 0.02f);
        Directory.CreateDirectory(ToFull(texFolder));

        using (var zip = ZipFile.OpenRead(zipPath))
        {
            var all = new List<Cand>();
            foreach (var e in zip.Entries)
            {
                if (string.IsNullOrEmpty(e.Name)) continue;                         // folder entry
                if (e.FullName.StartsWith("__MACOSX") || e.Name.StartsWith("._")) continue;
                string ext = Path.GetExtension(e.Name).ToLowerInvariant();
                if (!ImgExt.Contains(ext)) continue;

                int res; bool dx;
                Kind k = Classify(Path.GetFileNameWithoutExtension(e.Name), out res, out dx);
                if (k == Kind.None) { unknown.Add(e.FullName); continue; }
                all.Add(new Cand { Entry = e, Kind = k, Res = res, Dx = dx, Ext = ext });
            }

            foreach (var g in all.GroupBy(x => x.Kind))
            {
                Kind gk = g.Key;
                chosen[gk] = g.OrderByDescending(x => x.Res)                        // highest resolution
                              .ThenBy(x => x.Dx ? 1 : 0)                            // prefer OpenGL normals
                              .ThenByDescending(x => FormatRank(x.Ext, gk))         // best format
                              .ThenByDescending(x => x.Entry.Length)
                              .First();
            }

            if (chosen.Count == 0)
                throw new Exception("No recognizable texture maps found. Files in zip:\n" +
                                    string.Join("\n", zip.Entries.Select(x => x.FullName)));

            // extract only what we need
            foreach (var kv in chosen)
            {
                bool proc = NeedsProcessing(kv.Key, kv.Value, chosen);
                string p = texFolder + "/" + baseName + "_" + kv.Key + (proc ? "_src" : "") + kv.Value.Ext;
                kv.Value.Entry.ExtractToFile(ToFull(p), true);
                rawPath[kv.Key] = p;
                if (proc) toDelete.Add(p);
            }
        }

        Texture2D tAlbedo = null, tNormal = null, tPacked = null, tAO = null, tHeight = null, tEmission = null;
        bool hasOpacity = false;

        try
        {
            Progress("Importing textures", 0.15f);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // raw (linear, uncompressed) versions of everything that must be baked
            var raw = new Dictionary<Kind, Texture2D>();
            foreach (var kv in chosen)
                if (NeedsProcessing(kv.Key, kv.Value, chosen)) raw[kv.Key] = PrepRaw(rawPath[kv.Key]);

            // ---------- Albedo
            if (chosen.ContainsKey(Kind.Albedo))
            {
                Progress("Albedo", 0.3f);
                var c = chosen[Kind.Albedo];
                if (!raw.ContainsKey(Kind.Albedo))
                {
                    ConfigureImporter(rawPath[Kind.Albedo], false, true, false, false);
                    tAlbedo = Load(rawPath[Kind.Albedo]);
                }
                else
                {
                    var src = raw[Kind.Albedo];
                    int w = src.width, h = src.height;
                    var px = Read(src, w, h);
                    if (c.Ext == ".exr")
                    {
                        var lut = LinearToSrgbLut();
                        for (int i = 0; i < px.Length; i++) { px[i].r = lut[px[i].r]; px[i].g = lut[px[i].g]; px[i].b = lut[px[i].b]; }
                    }
                    hasOpacity = raw.ContainsKey(Kind.Opacity);
                    if (hasOpacity)
                    {
                        var op = Read(raw[Kind.Opacity], w, h);
                        for (int i = 0; i < px.Length; i++) px[i].a = op[i].r;
                    }
                    else for (int i = 0; i < px.Length; i++) px[i].a = 255;

                    string outp = texFolder + "/" + baseName + "_Albedo.png";
                    WritePng(outp, px, w, h);
                    ConfigureImporter(outp, false, true, hasOpacity, false);
                    tAlbedo = Load(outp);
                }
            }

            // ---------- Normal
            if (chosen.ContainsKey(Kind.Normal))
            {
                Progress("Normal", 0.45f);
                var c = chosen[Kind.Normal];
                if (!raw.ContainsKey(Kind.Normal))
                {
                    ConfigureImporter(rawPath[Kind.Normal], true, false, false, true);
                    tNormal = Load(rawPath[Kind.Normal]);
                }
                else
                {
                    var src = raw[Kind.Normal];
                    int w = src.width, h = src.height;
                    var px = Read(src, w, h);
                    for (int i = 0; i < px.Length; i++)
                    {
                        if (c.Dx) px[i].g = (byte)(255 - px[i].g);   // DirectX -> OpenGL (Unity)
                        px[i].a = 255;
                    }
                    string outp = texFolder + "/" + baseName + "_Normal.png";
                    WritePng(outp, px, w, h);
                    ConfigureImporter(outp, true, false, false, true);
                    tNormal = Load(outp);
                }
            }

            // ---------- Metallic + Smoothness (smoothness = 1 - roughness, stored in alpha)
            var srcs = new[] { Kind.Metallic, Kind.Roughness, Kind.Gloss, Kind.ARM }.Where(raw.ContainsKey).ToList();
            if (srcs.Count > 0)
            {
                Progress("Metallic / Smoothness", 0.6f);
                int w = srcs.Max(k => raw[k].width), h = srcs.Max(k => raw[k].height);
                Color32[] m = raw.ContainsKey(Kind.Metallic) ? Read(raw[Kind.Metallic], w, h) : null;
                Color32[] r = raw.ContainsKey(Kind.Roughness) ? Read(raw[Kind.Roughness], w, h) : null;
                Color32[] gl = raw.ContainsKey(Kind.Gloss) ? Read(raw[Kind.Gloss], w, h) : null;
                Color32[] arm = raw.ContainsKey(Kind.ARM) ? Read(raw[Kind.ARM], w, h) : null;

                var o = new Color32[w * h];
                for (int i = 0; i < o.Length; i++)
                {
                    byte metal = m != null ? m[i].r : (arm != null ? arm[i].b : (byte)0);
                    byte smooth;
                    if (r != null) smooth = (byte)(255 - r[i].r);
                    else if (arm != null) smooth = (byte)(255 - arm[i].g);
                    else if (gl != null) smooth = gl[i].r;
                    else smooth = 128;
                    o[i] = new Color32(metal, metal, metal, smooth);
                }
                string outp = texFolder + "/" + baseName + "_MetallicSmoothness.png";
                WritePng(outp, o, w, h);
                ConfigureImporter(outp, false, false, false, true);
                tPacked = Load(outp);
            }

            // ---------- Ambient occlusion (separate map, or R channel of ARM/ORM)
            if (raw.ContainsKey(Kind.AO) || raw.ContainsKey(Kind.ARM))
            {
                Progress("Occlusion", 0.75f);
                bool fromAo = raw.ContainsKey(Kind.AO);
                var src = fromAo ? raw[Kind.AO] : raw[Kind.ARM];
                tAO = WriteGray(src, texFolder + "/" + baseName + "_AO.png");
            }

            // ---------- Height
            if (raw.ContainsKey(Kind.Height))
            {
                Progress("Height", 0.85f);
                tHeight = WriteGray(raw[Kind.Height], texFolder + "/" + baseName + "_Height.png");
            }

            // ---------- Emission
            if (chosen.ContainsKey(Kind.Emission))
            {
                var c = chosen[Kind.Emission];
                if (!raw.ContainsKey(Kind.Emission))
                {
                    ConfigureImporter(rawPath[Kind.Emission], false, true, false, false);
                    tEmission = Load(rawPath[Kind.Emission]);
                }
                else
                {
                    var src = raw[Kind.Emission];
                    var px = Read(src, src.width, src.height);
                    var lut = LinearToSrgbLut();
                    for (int i = 0; i < px.Length; i++) { px[i].r = lut[px[i].r]; px[i].g = lut[px[i].g]; px[i].b = lut[px[i].b]; px[i].a = 255; }
                    string outp = texFolder + "/" + baseName + "_Emission.png";
                    WritePng(outp, px, src.width, src.height);
                    ConfigureImporter(outp, false, true, false, false);
                    tEmission = Load(outp);
                }
            }

            Progress("Creating material", 0.95f);
            var mat = BuildMaterial(folder + "/" + baseName + ".mat", tAlbedo, tNormal, tPacked, tAO, tHeight, tEmission,
                                    tAlbedo != null && hasOpacity);

            Debug.Log("[PBR Zip] " + baseName + " -> " + folder + "\n" +
                      string.Join("\n", chosen.Select(kv => "  " + kv.Key + ": " + kv.Value.Entry.FullName)) +
                      (unknown.Count > 0 ? "\n  ignored: " + string.Join(", ", unknown) : ""));
            if (tAlbedo == null) Debug.LogWarning("[PBR Zip] " + baseName + ": no albedo/diffuse/color map found.");
            if (tNormal == null) Debug.LogWarning("[PBR Zip] " + baseName + ": no normal map found.");
            return mat;
        }
        finally
        {
            foreach (var p in toDelete) AssetDatabase.DeleteAsset(p);   // remove baked source files
        }
    }

    // ------------------------------------------------------------ texture helpers
    static Texture2D Load(string path) { return AssetDatabase.LoadAssetAtPath<Texture2D>(path); }

    static Texture2D PrepRaw(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) throw new Exception("Cannot import as texture: " + path);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 8192;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = false;
        imp.isReadable = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
        var t = Load(path);
        if (t == null) throw new Exception("Import failed: " + path);
        return t;
    }

    // Reads any texture (jpg/png/exr/...) as raw linear RGBA32 at the requested size
    static Color32[] Read(Texture2D src, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var prev = RenderTexture.active;
        Graphics.Blit(src, rt);
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        var px = t.GetPixels32();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        DestroyImmediate(t);
        return px;
    }

    static Texture2D WriteGray(Texture2D src, string assetPath)
    {
        int w = src.width, h = src.height;
        var px = Read(src, w, h);
        for (int i = 0; i < px.Length; i++) { byte v = px[i].r; px[i] = new Color32(v, v, v, 255); }
        WritePng(assetPath, px, w, h);
        ConfigureImporter(assetPath, false, false, false, false);
        return Load(assetPath);
    }

    static void WritePng(string assetPath, Color32[] px, int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        t.SetPixels32(px);
        t.Apply(false);
        File.WriteAllBytes(ToFull(assetPath), t.EncodeToPNG());
        DestroyImmediate(t);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
    }

    static void ConfigureImporter(string path, bool normal, bool srgb, bool alphaIsTransparency, bool hq)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) throw new Exception("No TextureImporter for " + path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (!normal) imp.sRGBTexture = srgb;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = alphaIsTransparency;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 8;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 8192;
        imp.textureCompression = hq ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        imp.isReadable = false;
        imp.SaveAndReimport();
    }

    static byte[] LinearToSrgbLut()
    {
        var l = new byte[256];
        for (int i = 0; i < 256; i++)
            l[i] = (byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.LinearToGammaSpace(i / 255f)) * 255f);
        return l;
    }

    // ------------------------------------------------------------ material
    static void SetTex(Material m, string prop, Texture t, string keyword)
    {
        m.SetTexture(prop, t);
        if (keyword == null) return;
        if (t != null) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
    }

    static Material BuildMaterial(string matPath, Texture albedo, Texture normal, Texture packed,
                                  Texture ao, Texture height, Texture emission, bool alphaClip)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new Exception("URP Lit shader not found. Is the Universal Render Pipeline package installed?");

        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        bool isNew = mat == null;
        if (isNew) mat = new Material(shader); else mat.shader = shader;

        // Surface options (as in the reference screenshot)
        mat.SetFloat("_WorkflowMode", 1f);          // Metallic
        mat.DisableKeyword("_SPECULAR_SETUP");
        mat.SetFloat("_Surface", 0f);               // Opaque
        mat.SetFloat("_Cull", 2f);                  // Render Face: Front
        mat.SetFloat("_ReceiveShadows", 1f);
        mat.DisableKeyword("_RECEIVE_SHADOWS_OFF");

        // Surface inputs
        mat.SetColor("_BaseColor", Color.white);
        SetTex(mat, "_BaseMap", albedo, null);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);

        SetTex(mat, "_BumpMap", normal, "_NORMALMAP");
        mat.SetFloat("_BumpScale", 1f);

        SetTex(mat, "_MetallicGlossMap", packed, "_METALLICSPECGLOSSMAP");
        mat.SetFloat("_SmoothnessTextureChannel", 0f);               // Source: Metallic Alpha
        mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", packed != null ? 1f : 0.5f);

        SetTex(mat, "_ParallaxMap", height, "_PARALLAXMAP");
        mat.SetFloat("_Parallax", HeightScale);

        SetTex(mat, "_OcclusionMap", ao, "_OCCLUSIONMAP");
        mat.SetFloat("_OcclusionStrength", 1f);

        if (emission != null)
        {
            mat.SetTexture("_EmissionMap", emission);
            mat.SetColor("_EmissionColor", Color.white);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            mat.SetTexture("_EmissionMap", null);
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        // Alpha clipping only if an opacity map exists
        mat.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
        mat.SetFloat("_Cutoff", 0.5f);
        if (alphaClip) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", alphaClip ? "TransparentCutout" : "Opaque");
        mat.renderQueue = alphaClip ? (int)RenderQueue.AlphaTest : -1;

        // Tiling / offset
        var tiling = new Vector2(TileX, TileY);
        mat.SetTextureScale("_BaseMap", tiling);
        mat.SetTextureOffset("_BaseMap", Vector2.zero);
        if (mat.HasProperty("_MainTex")) { mat.SetTextureScale("_MainTex", tiling); mat.SetTextureOffset("_MainTex", Vector2.zero); }

        if (isNew) AssetDatabase.CreateAsset(mat, matPath);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}