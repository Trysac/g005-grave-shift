using System;
using System.IO;
using GraveShift.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace GraveShift.EditorTools
{
    /// <summary>
    /// Generates the materials, art asset, icon, scene and player settings from code, and builds
    /// the players, so every binary asset can be recreated from text. Batch mode:
    /// <code>
    /// Unity -batchmode -quit -projectPath . -executeMethod GraveShift.EditorTools.ProjectBuilder.SetUpProject
    /// Unity -batchmode -quit -projectPath . -executeMethod GraveShift.EditorTools.ProjectBuilder.BuildWindows -buildOutput &lt;folder&gt;
    /// Unity -batchmode -quit -projectPath . -executeMethod GraveShift.EditorTools.ProjectBuilder.BuildWebGL -buildOutput &lt;folder&gt;
    /// </code>
    /// </summary>
    public static class ProjectBuilder
    {
        const string ScenePath = "Assets/Scenes/Graveyard.unity";
        const string MaterialFolder = "Assets/Art/Materials";
        const string ArtPath = "Assets/Art/GameArt.asset";
        const string SoftDotPath = "Assets/Art/SoftDot.png";
        const string IconPath = "Assets/Art/AppIcon.png";
        const string AudioFolder = "Assets/Audio";
        const string LayoutPath = "Assets/UI/Hud.uxml";
        const string ThemePath = "Assets/UI/HudTheme.tss";
        const string PanelSettingsPath = "Assets/UI/HudPanelSettings.asset";

        static readonly Color Night = Hex("#0a0d16");

        [MenuItem("Grave Shift/Regenerate Art, Scene and Player Settings")]
        public static void SetUpProject()
        {
            GameArt art = CreateArt();
            PanelSettings panel = CreatePanelSettings();
            CreateScene(art, panel);
            ConfigurePlayer(CreateIcon());
            AssetDatabase.SaveAssets();
            Debug.Log("Grave Shift project set up.");
        }

        /// <summary>
        /// Enters play mode and lets ScreenshotScenarios capture the README screenshots, then exits.
        /// Run in batch mode without -quit: <c>-executeMethod ...CaptureScreenshots -screenshot &lt;folder&gt;</c>.
        /// </summary>
        public static void CaptureScreenshots()
        {
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "GraveShift.exe");

        public static void BuildWebGL() => Build(BuildTarget.WebGL, string.Empty);

        // ---- Art ----

        static GameArt CreateArt()
        {
            Directory.CreateDirectory(MaterialFolder);
            var art = AssetDatabase.LoadAssetAtPath<GameArt>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<GameArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }

            art.Ground = Lit("Ground", "#2c3a2a", 0.05f);
            art.GroundOuter = Lit("GroundOuter", "#151b17", 0.02f);
            art.Dirt = Lit("Dirt", "#3a3530", 0.04f);
            art.Stone = Lit("Stone", "#8b909a", 0.2f);
            art.StoneDark = Lit("StoneDark", "#5d626c", 0.15f);
            art.Moss = Lit("Moss", "#4f6b3a", 0.05f);
            art.Wood = Lit("Wood", "#3b2c22", 0.08f);
            art.Iron = Lit("Iron", "#2b2e35", 0.55f, metallic: 0.6f);
            art.LanternGlow = Glowing("LanternGlow", "#ffb455", "#ff9a33", 2.2f);

            art.Coat = Lit("Coat", "#3d5a8c", 0.25f, emission: "#000000");
            art.Skin = Lit("Skin", "#e8bf96", 0.3f, emission: "#000000");
            art.Hat = Lit("Hat", "#2a2320", 0.2f, emission: "#000000");
            art.Gun = Lit("Gun", "#3a3d45", 0.7f, metallic: 0.7f, emission: "#000000");

            art.WalkerShirt = Lit("WalkerShirt", "#7a4b3a", 0.1f, emission: "#000000");
            art.WalkerSkin = Lit("WalkerSkin", "#8fae6b", 0.15f, emission: "#000000");
            art.Trousers = Lit("Trousers", "#3b3a46", 0.1f, emission: "#000000");
            art.RunnerSkin = Lit("RunnerSkin", "#a9b9bf", 0.2f, emission: "#000000");
            art.SpitterBody = Lit("SpitterBody", "#6a4f86", 0.2f, emission: "#000000");
            art.SpitterMouth = Glowing("SpitterMouth", "#b6ff3b", "#7ccf1a", 1.4f);
            art.BloaterBody = Lit("BloaterBody", "#a3a24f", 0.35f, emission: "#000000");
            art.Pustule = Glowing("Pustule", "#ff9a3b", "#ff6a10", 1.6f);
            art.LichRobe = Lit("LichRobe", "#3a2152", 0.25f, emission: "#000000");
            art.Bone = Lit("Bone", "#e9e2cc", 0.3f, emission: "#000000");
            art.LichOrb = Glowing("LichOrb", "#ff55dd", "#ff2fd0", 2.4f);
            art.EyeGlow = Glowing("EyeGlow", "#ff4a3a", "#ff2a1a", 2.4f);

            art.Gold = Glowing("Gold", "#f2c14e", "#b98318", 0.8f, smoothness: 0.75f, metallic: 0.6f);
            art.Heart = Glowing("Heart", "#ff3b4e", "#d81a30", 1f);

            art.BulletPlayer = Unlit("BulletPlayer", "#fff1b8");
            art.BulletBile = Unlit("BulletBile", "#d9ff7a");
            art.BulletEmber = Unlit("BulletEmber", "#ffc27a");
            art.BulletCurse = Unlit("BulletCurse", "#ff9cf0");
            art.BulletFrost = Unlit("BulletFrost", "#b8f2ff");

            Texture2D dot = CreateSoftDot();
            art.ParticleAdditive = Particle("ParticleAdditive", dot, additive: true, tint: new Color(0.5f, 0.5f, 0.5f, 0.5f));
            art.ParticleAlpha = Particle("ParticleAlpha", dot, additive: false, tint: new Color(0.5f, 0.5f, 0.5f, 0.5f));
            art.BlobShadow = Particle("BlobShadow", dot, additive: false, tint: new Color(0f, 0f, 0f, 0.42f));

            art.CubeMesh = PrimitiveMesh(PrimitiveType.Cube);
            art.SphereMesh = PrimitiveMesh(PrimitiveType.Sphere);
            art.CylinderMesh = PrimitiveMesh(PrimitiveType.Cylinder);
            art.CapsuleMesh = PrimitiveMesh(PrimitiveType.Capsule);
            art.QuadMesh = PrimitiveMesh(PrimitiveType.Quad);

            art.ArenaMusic = Clip("arena_theme", music: true);
            art.TitleMusic = Clip("title_theme", music: true);
            art.Shoot = Clip("shoot");
            art.EnemyShoot = Clip("enemy_shoot");
            art.Hit = Clip("hit");
            art.EnemyDie = Clip("enemy_die");
            art.Burst = Clip("burst");
            art.PlayerHurt = Clip("player_hurt");
            art.Dash = Clip("dash");
            art.Coin = Clip("coin");
            art.Heal = Clip("heal");
            art.WaveStart = Clip("wave_start");
            art.WaveClear = Clip("wave_clear");
            art.Upgrade = Clip("upgrade");
            art.BossRoar = Clip("boss_roar");
            art.GameOver = Clip("game_over");
            art.Click = Clip("click");
            art.Denied = Clip("denied");

            EditorUtility.SetDirty(art);
            return art;
        }

        /// <summary>The exact mesh GameObject.CreatePrimitive uses for a shape (the probe's collider is discarded).</summary>
        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject probe = GameObject.CreatePrimitive(type);
            Mesh mesh = probe.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(probe);
            return mesh;
        }

        /// <summary>A Standard material; emission is enabled (black) on characters so hits can flash them.</summary>
        static Material Lit(string name, string color, float smoothness, float metallic = 0f, string emission = null)
        {
            Material material = MaterialAt(name, Shader.Find("Standard"));
            material.color = Hex(color);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            if (emission != null)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", Hex(emission));
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A Standard material that glows in the dark (eyes, lanterns, bile, curses).</summary>
        static Material Glowing(string name, string color, string glow, float intensity, float smoothness = 0.4f, float metallic = 0f)
        {
            Material material = Lit(name, color, smoothness, metallic, "#000000");
            material.SetColor("_EmissionColor", Hex(glow) * intensity);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Unlit(string name, string color)
        {
            Material material = MaterialAt(name, Shader.Find("Unlit/Color"));
            material.color = Hex(color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Particle(string name, Texture2D texture, bool additive, Color tint)
        {
            Material material = MaterialAt(name, Shader.Find("Legacy Shaders/Particles/" + (additive ? "Additive" : "Alpha Blended")));
            material.mainTexture = texture;
            material.SetColor("_TintColor", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material MaterialAt(string name, Shader shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            return material;
        }

        /// <summary>A small white disc with a soft edge for every particle, glow and shadow.</summary>
        static Texture2D CreateSoftDot()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha * (3f - 2f * alpha)));
                }
            }
            texture.Apply();
            File.WriteAllBytes(SoftDotPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SoftDotPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SoftDotPath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDotPath);
        }

        static AudioClip Clip(string name, bool music = false)
        {
            string path = $"{AudioFolder}/{name}.ogg";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null)
            {
                Debug.LogWarning($"Missing {path}: run python tools/audio/build.py first.");
                return null;
            }
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---- UI ----

        static PanelSettings CreatePanelSettings()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelSettingsPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.clearColor = false;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        // ---- Scene ----

        static void CreateScene(GameArt art, PanelSettings panel)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Night;
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 90f;
            cameraObject.AddComponent<AudioListener>();
            CameraRig rig = cameraObject.AddComponent<CameraRig>();

            var moonObject = new GameObject("Moonlight");
            var moon = moonObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Hex("#a9bcff");
            moon.intensity = 0.62f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moonObject.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            var rimObject = new GameObject("Rim light");
            var rim = rimObject.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = Hex("#5a3d7a");
            rim.intensity = 0.35f;
            rim.shadows = LightShadows.None;
            rimObject.transform.rotation = Quaternion.Euler(30f, 150f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#36406a");
            RenderSettings.ambientEquatorColor = Hex("#232a3c");
            RenderSettings.ambientGroundColor = Hex("#111318");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Night;
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 52f;

            var ui = new GameObject("HUD");
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            Hud hud = ui.AddComponent<Hud>();

            var game = new GameObject("Game");
            var director = game.AddComponent<GameDirector>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("art").objectReferenceValue = art;
            serialized.FindProperty("hud").objectReferenceValue = hud;
            serialized.FindProperty("cameraRig").objectReferenceValue = rig;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ConfigurePlayer(Texture2D icon)
        {
            PlayerSettings.companyName = "Trysac";
            PlayerSettings.productName = "Grave Shift";
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
            var standaloneIcons = new Texture2D[sizes.Length];
            Array.Fill(standaloneIcons, icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Any);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // Static hosts such as GitHub Pages do not send Content-Encoding for .br/.gz files.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
        }

        // ---- Icon: a tombstone against a lantern-amber moon, ringed by a bullet pattern ----

        static Texture2D CreateIcon()
        {
            const int size = 1024;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = IconPixel(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(IconPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        static Color IconPixel(float x, float y)
        {
            const float aa = 1.5f;
            float tile = RoundedBox(x, y, 470f, 470f, 180f);
            Color color = Color.Lerp(Hex("#0b1020"), Hex("#1d2a4a"), Mathf.Clamp01((y + 470f) / 940f));
            color.a = Coverage(-tile, aa);

            // The moon, with a soft halo.
            float moon = Length(x, y - 90f) - 250f;
            color = Over(color, Hex("#f2b544"), Mathf.Clamp01(1f - (moon + 0f) / 120f) * 0.25f * Coverage(-tile, aa));
            color = Over(color, Hex("#f7c766"), Coverage(-moon, aa));
            color = Over(color, Hex("#e3a53a"), Coverage(-(Length(x + 80f, y - 160f) - 50f), aa) * 0.6f);
            color = Over(color, Hex("#e3a53a"), Coverage(-(Length(x - 95f, y - 20f) - 32f), aa) * 0.6f);

            // A ring of magenta bullets around the moon.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f + 0.13f;
                float bx = Mathf.Cos(angle) * 360f;
                float by = Mathf.Sin(angle) * 360f + 90f;
                float bullet = Length(x - bx, y - by) - 30f;
                color = Over(color, Hex("#ff4fd8"), Coverage(-(bullet - 14f), aa) * 0.35f * color.a);
                color = Over(color, Hex("#ffd6f6"), Coverage(-bullet, aa) * color.a);
            }

            // Ground and a rounded tombstone in silhouette.
            float ground = y + 330f;
            color = Over(color, Hex("#070a12"), Coverage(-ground, aa) * Coverage(-tile, aa));
            float stone = Mathf.Min(RoundedBox(x, y + 150f, 170f, 190f, 20f), Length(x, y - 40f) - 170f);
            stone = Mathf.Max(stone, -(y + 340f));
            color = Over(color, Hex("#070a12"), Coverage(-(stone - 16f), aa) * Coverage(-tile, aa));
            color = Over(color, Hex("#2d3448"), Coverage(-stone, aa));
            // A cross carved into the stone.
            float cross = Mathf.Min(RoundedBox(x, y + 60f, 22f, 110f, 6f), RoundedBox(x, y + 10f, 75f, 22f, 6f));
            color = Over(color, Hex("#141927"), Coverage(-cross, aa));
            return color;
        }

        static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static float RoundedBox(float x, float y, float halfWidth, float halfHeight, float radius)
        {
            float qx = Mathf.Abs(x) - (halfWidth - radius);
            float qy = Mathf.Abs(y) - (halfHeight - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        static float Coverage(float inside, float width) => Mathf.Clamp01(inside / width + 0.5f);

        static Color Over(Color below, Color above, float amount)
        {
            Color mixed = Color.Lerp(below, above, amount);
            mixed.a = below.a;
            return mixed;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;

        // ---- Builds ----

        static void Build(BuildTarget target, string fileName)
        {
            string folder = Argument("-buildOutput");
            if (string.IsNullOrEmpty(folder))
            {
                throw new ArgumentException("Pass -buildOutput <folder> outside the repository.");
            }
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = target,
                locationPathName = string.IsNullOrEmpty(fileName) ? folder : Path.Combine(folder, fileName),
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"Build {target}: {summary.result}, {summary.totalSize / (1024 * 1024f):0.0} MB, {summary.totalErrors} errors.");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
