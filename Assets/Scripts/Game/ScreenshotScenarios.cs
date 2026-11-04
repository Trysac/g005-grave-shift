using System;
using System.Collections;
using System.IO;
using GraveShift.Core;
using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>
    /// Opt-in capture of README screenshots: <c>GraveShift.exe -screenshot &lt;folder&gt; -scenario title,horde,patterns,shop,boss,gameover</c>.
    /// Without the -screenshot argument nothing is created, so normal runs and WebGL builds
    /// (which have no command line) are unaffected. Scenarios run in the order given.
    /// The same hook runs inside the editor (ProjectBuilder.CaptureScreenshots), which renders
    /// the camera and the HUD off screen and blends them, for machines that cannot run the player.
    /// Adding <c>-frames N [-fps F]</c> records N numbered frames per scenario at a fixed timestep
    /// (into &lt;folder&gt;/&lt;scenario&gt;/) instead of one still, e.g. <c>-scenario gameplay -frames 90 -fps 15</c>.
    /// </summary>
    public sealed class ScreenshotScenarios : MonoBehaviour
    {
        const string DefaultScenarios = "title,horde,patterns,shop,boss,gameover";
        const int Width = 1280;
        const int Height = 720;

        string folder;
        string[] scenarios;
        int frames;
        int fps;
        RenderTexture sceneTarget;
        RenderTexture uiTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartWhenRequested()
        {
            string target = Argument("-screenshot");
            if (string.IsNullOrEmpty(target))
            {
                return;
            }
            var host = new GameObject(nameof(ScreenshotScenarios)).AddComponent<ScreenshotScenarios>();
            host.folder = target;
            host.scenarios = (Argument("-scenario") ?? DefaultScenarios).Split(',');
            host.frames = int.TryParse(Argument("-frames"), out int count) ? count : 0;
            host.fps = int.TryParse(Argument("-fps"), out int rate) ? rate : 15;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            var director = FindAnyObjectByType<GameDirector>();
            director.UseMemoryStore(12850);
            if (Application.isEditor)
            {
                RenderOffscreen(director);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (string raw in scenarios)
            {
                string scenario = raw.Trim();
                director.Seed(StableSeed(scenario));
                if (frames > 0)
                {
                    yield return Record(director, scenario);
                    continue;
                }
                yield return Stage(director, scenario);
                Texture2D shot;
                if (Application.isEditor)
                {
                    yield return null;
                    shot = CaptureOffscreen();
                }
                else
                {
                    yield return new WaitForEndOfFrame();
                    shot = ScreenCapture.CaptureScreenshotAsTexture();
                }
                File.WriteAllBytes(Path.Combine(folder, scenario + ".png"), shot.EncodeToPNG());
                Destroy(shot);
                Debug.Log($"Saved screenshot {scenario}.png");
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Stages <paramref name="scenario"/>, then saves <see cref="frames"/> frames while game time
        /// advances exactly 1/<see cref="fps"/> s per frame, however long each capture takes.
        /// </summary>
        IEnumerator Record(GameDirector director, string scenario)
        {
            string target = Path.Combine(folder, scenario);
            Directory.CreateDirectory(target);
            yield return Stage(director, scenario);
            Coroutine pilot = scenario == "gameplay" ? StartCoroutine(Fight(director)) : null;
            Time.captureFramerate = fps;
            for (int i = 0; i < frames; i++)
            {
                Texture2D shot;
                if (Application.isEditor)
                {
                    yield return null;
                    shot = CaptureOffscreen();
                }
                else
                {
                    yield return new WaitForEndOfFrame();
                    shot = ScreenCapture.CaptureScreenshotAsTexture();
                }
                File.WriteAllBytes(Path.Combine(target, $"frame_{i:0000}.png"), shot.EncodeToPNG());
                Destroy(shot);
            }
            Time.captureFramerate = 0;
            if (pilot != null)
            {
                StopCoroutine(pilot);
            }
            Debug.Log($"Saved {frames} frames of {scenario} at {fps} fps.");
        }

        /// <summary>The soak bot, kept alive for the recording: kite, shoot the nearest enemy, dash from bullets.</summary>
        static IEnumerator Fight(GameDirector director)
        {
            while (true)
            {
                Steer(director);
                yield return null;
            }
        }

        static IEnumerator Stage(GameDirector director, string scenario)
        {
            director.ScriptedInput = false;
            director.Invincible = false;
            switch (scenario)
            {
                case "title":
                    director.ToTitle();
                    yield return new WaitForSecondsRealtime(2f);
                    break;
                case "horde":
                    yield return Run(director);
                    for (int i = 0; i < 9; i++)
                    {
                        float angle = 0.6f + i * 0.42f;
                        director.SpawnNow(i % 3 == 2 ? EnemyKind.Runner : EnemyKind.Walker, Vec2.FromAngle(angle) * (5.5f + (i % 3) * 1.4f));
                    }
                    director.ScriptedFire = true;
                    yield return AimAtNearest(director, 1.4f);
                    break;
                case "patterns":
                    yield return Run(director);
                    director.SpawnNow(EnemyKind.Bloater, new Vec2(-4f, 4.5f)).AttackTimer = 0.9f;
                    director.SpawnNow(EnemyKind.Bloater, new Vec2(4.5f, 3f)).AttackTimer = 0.2f;
                    director.SpawnNow(EnemyKind.Spitter, new Vec2(0.5f, 7f)).AttackTimer = 0.5f;
                    director.SpawnNow(EnemyKind.Spitter, new Vec2(-6.5f, -1f)).AttackTimer = 1.1f;
                    director.SpawnNow(EnemyKind.Walker, new Vec2(5.5f, -3f));
                    director.ScriptedFire = true;
                    yield return AimAtNearest(director, 1.25f);
                    director.ScriptedMove = new Vec2(1f, 0.2f);
                    director.TryDash(new Vec2(1f, 0.2f));
                    yield return AimAtNearest(director, 0.08f);
                    director.ScriptedMove = Vec2.Zero;
                    break;
                case "shop":
                    yield return Run(director);
                    director.Board.AddCoins(17);
                    director.Vitals.TryHurt(2);
                    yield return new WaitForSecondsRealtime(0.4f);
                    director.ClearWaveNow();
                    yield return WaitFor(director, RunPhase.Intermission, 4f);
                    yield return new WaitForSecondsRealtime(0.6f);
                    break;
                case "boss":
                    yield return Run(director);
                    for (int wave = 1; wave < Tuning.BossEvery; wave++)
                    {
                        director.ClearWaveNow();
                        yield return WaitFor(director, RunPhase.Intermission, 4f);
                        director.ChooseUpgrade(0);
                        yield return null;
                    }
                    director.Invincible = true;
                    director.ScriptedInput = true;
                    director.PlacePlayer(new Vec2(0f, -4.5f), new Vec2(0f, 1f));
                    float waited = 0f;
                    while (director.Enemies.Count == 0 && waited < 6f)
                    {
                        waited += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    // Bring the Lich into view instead of waiting for it to walk in.
                    EnemyAgent lich = director.Enemies[0];
                    lich.Position = new Vec2(0.5f, 3.2f);
                    lich.Rise = EnemyAgent.RiseTime;
                    director.ScriptedFire = true;
                    yield return AimAtNearest(director, 3.4f);
                    break;
                case "gameover":
                    yield return Run(director);
                    for (int i = 0; i < 5; i++)
                    {
                        director.SpawnNow(EnemyKind.Walker, Vec2.FromAngle(i * 1.2f) * 6f);
                    }
                    director.ClearWaveNow();
                    yield return WaitFor(director, RunPhase.Intermission, 4f);
                    director.ChooseUpgrade(0);
                    yield return new WaitForSecondsRealtime(0.3f);
                    director.Invincible = false;
                    director.KillPlayerNow();
                    yield return WaitFor(director, RunPhase.GameOver, 5f);
                    yield return new WaitForSecondsRealtime(1f);
                    break;
                case "gameplay":
                    yield return Run(director);
                    for (int i = 0; i < 10; i++)
                    {
                        EnemyKind kind = i % 5 == 4 ? EnemyKind.Spitter : i % 5 == 2 ? EnemyKind.Runner : i == 7 ? EnemyKind.Bloater : EnemyKind.Walker;
                        director.SpawnNow(kind, Vec2.FromAngle(0.3f + i * 0.63f) * (5f + (i % 3) * 1.5f));
                    }
                    director.ScriptedFire = true;
                    yield return AimAtNearest(director, 0.6f);
                    break;
                case "soak":
                    yield return Soak(director);
                    break;
                default:
                    Debug.LogWarning($"Unknown screenshot scenario '{scenario}'.");
                    break;
            }
            director.ScriptedFire = false;
        }

        /// <summary>
        /// A balance smoke run (not a screenshot): a simple bot kites around the nearest enemy,
        /// shoots it, dashes away from close bullets and takes the first upgrade, until it falls
        /// or three minutes pass. The log shows how far the difficulty curve lets it get.
        /// </summary>
        static IEnumerator Soak(GameDirector director)
        {
            director.StartRun();
            director.ScriptedInput = true;
            int lastWave = 0;
            int lastHealth = director.Vitals.Health;
            float t = 0f;
            while (t < 180f && director.Phase != RunPhase.GameOver)
            {
                t += Time.deltaTime;
                if (director.Wave != lastWave)
                {
                    lastWave = director.Wave;
                    Debug.Log($"Soak: wave {lastWave} at {t:0}s, health {director.Vitals.Health}/{director.Vitals.Max}, score {director.Board.Score}, coins {director.Board.Coins}.");
                }
                if (director.Vitals.Health < lastHealth)
                {
                    Debug.Log($"Soak: hurt at {t:0.0}s on wave {director.Wave}, nearest shot {director.NearestHostileShot(director.PlayerPosition):0.0} m, {director.Enemies.Count} enemies, {director.HostileShots} enemy bullets.");
                }
                lastHealth = director.Vitals.Health;
                if (director.Phase == RunPhase.Intermission && director.Offer.Count > 0)
                {
                    director.ChooseUpgrade(0);
                }
                Steer(director);
                yield return null;
            }
            Debug.Log($"Soak: ended in {director.Phase} on wave {director.Wave} after {t:0}s with score {director.Board.Score} and {director.Board.Kills} kills.");
            director.ScriptedMove = Vec2.Zero;
        }

        /// <summary>One frame of the soak bot's steering.</summary>
        static void Steer(GameDirector director)
        {
            EnemyAgent nearest = null;
            float best = float.MaxValue;
            foreach (EnemyAgent enemy in director.Enemies)
            {
                float d = (enemy.Position - director.PlayerPosition).LengthSquared;
                if (d < best)
                {
                    best = d;
                    nearest = enemy;
                }
            }
            Vec2 me = director.PlayerPosition;
            if (nearest != null)
            {
                Vec2 to = nearest.Position - me;
                director.ScriptedAim = to;
                director.ScriptedFire = true;
                Vec2 side = new Vec2(-to.Y, to.X).Normalized;
                Vec2 away = to.Length < 4f ? -to.Normalized : Vec2.Zero;
                Vec2 home = me.Length > 8f ? -me.Normalized : Vec2.Zero;
                director.ScriptedMove = (side + away * 1.5f + home).Normalized;
                if (director.NearestHostileShot(me) < 1.2f)
                {
                    director.TryDash(side);
                }
            }
            else
            {
                director.ScriptedFire = false;
                director.ScriptedMove = (-me).ClampLength(1f);
            }
        }

        static IEnumerator Run(GameDirector director)
        {
            director.StartRun();
            director.Invincible = true;
            director.ScriptedInput = true;
            director.ScriptedMove = Vec2.Zero;
            director.PlacePlayer(new Vec2(0f, -1f), new Vec2(0f, 1f));
            yield return new WaitForSecondsRealtime(1.7f); // let the wave banner fade
        }

        static IEnumerator AimAtNearest(GameDirector director, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                EnemyAgent nearest = null;
                float best = float.MaxValue;
                foreach (EnemyAgent enemy in director.Enemies)
                {
                    float d = (enemy.Position - director.PlayerPosition).LengthSquared;
                    if (d < best)
                    {
                        best = d;
                        nearest = enemy;
                    }
                }
                if (nearest != null)
                {
                    director.ScriptedAim = nearest.Position - director.PlayerPosition;
                }
                yield return null;
            }
        }

        static IEnumerator WaitFor(GameDirector director, RunPhase phase, float timeout)
        {
            float t = 0f;
            while (director.Phase != phase && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>Points the camera and the HUD panel at render textures of a fixed size.</summary>
        void RenderOffscreen(GameDirector director)
        {
            sceneTarget = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            uiTarget = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            Camera.main.targetTexture = sceneTarget;
            var document = director.Hud.GetComponent<UnityEngine.UIElements.UIDocument>();
            UnityEngine.UIElements.PanelSettings panel = Instantiate(document.panelSettings);
            panel.targetTexture = uiTarget;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            document.panelSettings = panel;
        }

        /// <summary>Blends the HUD over the 3D view, like the screen would show them.</summary>
        Texture2D CaptureOffscreen()
        {
            Color[] scene = Read(sceneTarget);
            Color[] ui = Read(uiTarget);
            for (int i = 0; i < scene.Length; i++)
            {
                Color over = ui[i];
                Color result = Color.Lerp(scene[i], new Color(over.r, over.g, over.b), over.a);
                result.a = 1f;
                scene[i] = result;
            }
            var shot = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            shot.SetPixels(scene);
            shot.Apply();
            return shot;
        }

        static Color[] Read(RenderTexture target)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            Color[] pixels = texture.GetPixels();
            Destroy(texture);
            return pixels;
        }

        static int StableSeed(string text)
        {
            int seed = 17;
            foreach (char c in text)
            {
                seed = seed * 31 + c;
            }
            return seed & 0xffff;
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
