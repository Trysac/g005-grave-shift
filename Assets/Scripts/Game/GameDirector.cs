using System.Collections.Generic;
using GraveShift.Core;
using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>
    /// Runs the night: reads input, steps the core rules for the gravekeeper, the dead, the
    /// bullets and the pickups, and turns every result into motion, particles, sound and HUD.
    /// The simulation runs on its own clock, so pause and hit-stop never touch Time.timeScale,
    /// and everything a run spawns is owned here and cleared on restart.
    /// </summary>
    public sealed class GameDirector : MonoBehaviour
    {
        const float GunHeight = 0.85f;
        const int MaxHostileShots = 700;
        const float ShootSoundGap = 0.07f;

        [SerializeField] GameArt art;
        [SerializeField] Hud hud;
        [SerializeField] CameraRig cameraRig;

        readonly RunFlow flow = new RunFlow();
        readonly List<EnemyAgent> enemies = new List<EnemyAgent>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Pickup> pickups = new List<Pickup>();
        readonly List<Vec2> neighbours = new List<Vec2>();
        readonly Trigger trigger = new Trigger();
        readonly Dash dash = new Dash();

        System.Random random = new System.Random();
        GameInput input;
        AudioDirector audioDirector;
        Arena arena;
        ShotPool shotPool;
        Transform fieldRoot;
        CharacterRig player;
        ScoreBoard board;
        PlayerStats stats;
        Vitals vitals;
        Loadout loadout;
        WavePlan plan;
        int nextSpawn;
        float waveClock;
        Vec2 playerPosition;
        Vec2 aim = new Vec2(0f, 1f);
        Vec2 moveVelocity;
        float walkPhase;
        float hitStop;
        float lastShootSound;
        float lastHitSound;
        IReadOnlyList<UpgradeKind> offer = new List<UpgradeKind>();
        int selectedOffer;
        int rerolls;
        float blinkTime;
        bool resuming;

        public RunPhase Phase => flow.Phase;
        public int Wave => flow.Wave;
        public ScoreBoard Board => board;
        public Vitals Vitals => vitals;
        public PlayerStats Stats => stats;
        public Loadout Loadout => loadout;
        public IReadOnlyList<EnemyAgent> Enemies => enemies;
        public int HostileShots { get; private set; }
        public int PlayerShots => shots.Count - HostileShots;
        public IReadOnlyList<UpgradeKind> Offer => offer;
        public Hud Hud => hud;
        public Vec2 PlayerPosition => playerPosition;

        /// <summary>Screenshots and tests turn this on to keep the player alive.</summary>
        public bool Invincible { get; set; }

        /// <summary>Screenshots and tests drive the player themselves.</summary>
        public bool ScriptedInput { get; set; }
        public Vec2 ScriptedMove { get; set; }
        public Vec2 ScriptedAim { get; set; } = new Vec2(0f, 1f);
        public bool ScriptedFire { get; set; }

        void Awake()
        {
            Shapes.Init(art);
            input = new GameInput();
            board = new ScoreBoard(new PlayerPrefsBestScoreStore());
            audioDirector = gameObject.AddComponent<AudioDirector>();
            audioDirector.Init();
            arena = Arena.Graveyard();
            ArenaView.Build(art, arena);
            fieldRoot = new GameObject("Field").transform;
            shotPool = new ShotPool(art, new GameObject("Bullets").transform);
            player = Models.Player(art);
            ResetPlayer();
            flow.PhaseChanged += OnPhaseChanged;

            hud.PlayClicked += StartRun;
            hud.RestartClicked += StartRun;
            hud.PauseClicked += TogglePause;
            hud.ResumeClicked += TogglePause;
            hud.TitleClicked += ToTitle;
            hud.RerollClicked += Reroll;
            hud.OfferClicked += ChooseUpgrade;
            hud.ButtonPressed += () => audioDirector.Play(art.Click, 0.6f);
        }

        void Start()
        {
            hud.SetMuted(audioDirector.Muted);
            ToTitle();
        }

        /// <summary>Uses a throwaway best-score store, so tests and screenshots never touch the real one.</summary>
        public void UseMemoryStore(int best = 0) => board = new ScoreBoard(new MemoryBestScoreStore(best));

        /// <summary>Seeds the waves and drops, for repeatable screenshots and tests.</summary>
        public void Seed(int seed) => random = new System.Random(seed);

        // ---- Flow ----

        public void StartRun()
        {
            ClearField();
            ResetPlayer();
            board.BeginRun();
            loadout = new Loadout();
            hitStop = 0f;
            cameraRig.Snap();
            flow.StartRun();
        }

        public void ToTitle()
        {
            ClearField();
            ResetPlayer();
            flow.ToTitle();
        }

        public void TogglePause()
        {
            resuming = flow.Phase == RunPhase.Paused;
            if (flow.TogglePause())
            {
                audioDirector.Play(art.Click, 0.6f);
            }
            resuming = false;
        }

        public void ChooseUpgrade(int index)
        {
            if (flow.Phase != RunPhase.Intermission || index < 0 || index >= offer.Count)
            {
                return;
            }
            UpgradeKind kind = offer[index];
            if (!loadout.Take(kind, stats, vitals))
            {
                audioDirector.Play(art.Denied);
                return;
            }
            audioDirector.Play(art.Upgrade, 0.8f, 0f);
            hud.Float(Shapes.World(playerPosition, 2.2f), UpgradeCatalog.Of(kind).Title, "combo");
            flow.NextWave();
        }

        public void Reroll()
        {
            if (flow.Phase != RunPhase.Intermission)
            {
                return;
            }
            if (!board.TrySpend(UpgradeCatalog.RerollCost(rerolls)))
            {
                audioDirector.Play(art.Denied);
                return;
            }
            rerolls++;
            audioDirector.Play(art.Coin, 0.7f);
            offer = UpgradeCatalog.Offer(random, loadout, vitals.Health < vitals.Max);
            selectedOffer = 0;
            RefreshShop();
        }

        void OnPhaseChanged(RunPhase phase)
        {
            if (resuming)
            {
                // Back from the pause menu: restore the screen, start nothing again.
                hud.ShowScreen(phase == RunPhase.Intermission ? HudScreen.Shop : HudScreen.Playing);
                audioDirector.SetDucked(phase == RunPhase.Intermission);
                if (phase == RunPhase.Intermission)
                {
                    RefreshShop();
                }
                return;
            }
            switch (phase)
            {
                case RunPhase.Title:
                    hud.ShowScreen(HudScreen.Title);
                    hud.SetTitleBest(board.Best);
                    hud.SetBoss(null, 0f);
                    hud.HideBanner();
                    audioDirector.PlayMusic(art.TitleMusic);
                    audioDirector.SetDucked(false);
                    cameraRig.Drift = 1f;
                    cameraRig.Target = Vector3.zero;
                    break;
                case RunPhase.Playing:
                    hud.ShowScreen(HudScreen.Playing);
                    audioDirector.PlayMusic(art.ArenaMusic);
                    audioDirector.SetDucked(false);
                    cameraRig.Drift = 0f;
                    BeginWave();
                    break;
                case RunPhase.WaveCleared:
                    hud.Banner("WAVE CLEARED", "good", 1100);
                    audioDirector.Play(art.WaveClear, 0.9f, 0f);
                    int bonus = board.WaveClearBonus(flow.Wave);
                    board.AddBonus(bonus);
                    hud.Float(Shapes.World(playerPosition, 2.4f), $"+{bonus}", "combo");
                    break;
                case RunPhase.Intermission:
                    rerolls = 0;
                    selectedOffer = 0;
                    offer = UpgradeCatalog.Offer(random, loadout, vitals.Health < vitals.Max);
                    hud.ShowScreen(HudScreen.Shop);
                    RefreshShop();
                    audioDirector.SetDucked(true);
                    break;
                case RunPhase.Paused:
                    hud.ShowScreen(HudScreen.Paused);
                    audioDirector.SetDucked(true);
                    break;
                case RunPhase.Dying:
                    hud.HideBanner();
                    audioDirector.SetDucked(true);
                    break;
                case RunPhase.GameOver:
                    board.EndRun();
                    hud.ShowScreen(HudScreen.GameOver);
                    hud.ShowResult(flow.Wave, board);
                    hud.SetBoss(null, 0f);
                    audioDirector.Play(art.GameOver, 0.9f, 0f);
                    audioDirector.PlayMusic(art.TitleMusic);
                    break;
            }
        }

        void BeginWave()
        {
            plan = WavePlanner.Plan(flow.Wave, random);
            nextSpawn = 0;
            waveClock = 0f;
            trigger.Reset();
            bool bossWave = plan.HasBoss;
            hud.Banner(bossWave ? $"WAVE {flow.Wave}  -  THE LICH" : $"WAVE {flow.Wave}", bossWave ? "boss" : null);
            audioDirector.Play(art.WaveStart, 0.9f, 0f);
        }

        void RefreshShop() => hud.ShowShop(flow.Wave, offer, loadout, selectedOffer, UpgradeCatalog.RerollCost(rerolls), board.Coins, input.UsingGamepad);

        // ---- Frame ----

        bool menuConsumedPress; // True on the frame a menu press changed the phase

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            if (input.Mute)
            {
                audioDirector.ToggleMute();
                hud.SetMuted(audioDirector.Muted);
            }
            RunPhase phaseBeforeMenus = flow.Phase;
            HandleMenus();
            // Space / A both confirm menus and dash: the press that starts a wave
            // must not also spend the dash on its first frame.
            menuConsumedPress = flow.Phase != phaseBeforeMenus;

            if (hitStop > 0f)
            {
                hitStop -= Time.unscaledDeltaTime;
            }
            else if (flow.IsSimulating)
            {
                Step(dt);
            }
            if (flow.Phase != RunPhase.Paused)
            {
                flow.Tick(dt);
            }
            UpdateViews(dt);
            UpdateHud();
        }

        void HandleMenus()
        {
            switch (flow.Phase)
            {
                case RunPhase.Title:
                    if (input.Confirm)
                    {
                        audioDirector.Play(art.Click, 0.6f);
                        StartRun();
                    }
                    break;
                case RunPhase.Playing:
                case RunPhase.WaveCleared:
                    if (input.Pause)
                    {
                        TogglePause();
                    }
                    break;
                case RunPhase.Paused:
                    if (input.Pause)
                    {
                        TogglePause();
                    }
                    else if (input.Restart)
                    {
                        StartRun();
                    }
                    else if (input.Menu)
                    {
                        ToTitle();
                    }
                    break;
                case RunPhase.Intermission:
                    if (input.Pause)
                    {
                        TogglePause();
                        break;
                    }
                    if (!flow.AcceptsMenuInput)
                    {
                        break;
                    }
                    int step = input.Navigate();
                    if (step != 0 && offer.Count > 0)
                    {
                        selectedOffer = (selectedOffer + step + offer.Count) % offer.Count;
                        audioDirector.Play(art.Click, 0.4f);
                        RefreshShop();
                    }
                    int choice = input.Choice;
                    if (choice >= 0)
                    {
                        ChooseUpgrade(choice);
                    }
                    else if (input.Select)
                    {
                        ChooseUpgrade(selectedOffer);
                    }
                    else if (input.Reroll)
                    {
                        Reroll();
                    }
                    break;
                case RunPhase.GameOver:
                    if (!flow.AcceptsMenuInput)
                    {
                        break;
                    }
                    if (input.Confirm || input.Restart)
                    {
                        audioDirector.Play(art.Click, 0.6f);
                        StartRun();
                    }
                    else if (input.Menu || input.Pause)
                    {
                        ToTitle();
                    }
                    break;
            }
        }

        /// <summary>Advances the battle by <paramref name="dt"/> seconds of game time.</summary>
        public void Step(float dt)
        {
            if (flow.Phase != RunPhase.Dying)
            {
                StepPlayer(dt);
            }
            if (flow.Phase == RunPhase.Playing)
            {
                StepSpawns(dt);
            }
            StepEnemies(dt);
            StepShots(dt);
            StepPickups(dt);
            board.Tick(dt);
            vitals.Tick(dt);
            blinkTime = Mathf.Max(blinkTime - dt, 0f);
            dash.Tick(dt);

            if (flow.Phase == RunPhase.Playing && plan != null && nextSpawn >= plan.Spawns.Count && enemies.Count == 0)
            {
                ClearHostileShots(true);
                flow.ClearWave();
            }
        }

        void StepPlayer(float dt)
        {
            Vec2 move = ScriptedInput ? ScriptedMove.ClampLength(1f) : input.Move();
            bool fire;
            if (ScriptedInput)
            {
                aim = ScriptedAim.Normalized;
                fire = ScriptedFire;
            }
            else
            {
                aim = input.Aim(Camera.main, Shapes.World(playerPosition, GunHeight), out fire);
                fire &= !(UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed
                    && hud.IsOverUi(UnityEngine.InputSystem.Mouse.current.position.ReadValue()));
            }

            if (!ScriptedInput && input.Dash && !menuConsumedPress)
            {
                TryDash(move.LengthSquared > 0.01f ? move : aim);
            }

            moveVelocity = Vec2.Lerp(moveVelocity, move * stats.MoveSpeed, 1f - Mathf.Exp(-dt * 18f));
            Vec2 velocity = dash.IsActive ? dash.Velocity : moveVelocity;
            playerPosition = arena.Resolve(playerPosition + velocity * dt, Tuning.PlayerRadius);
            walkPhase += dt * moveVelocity.Length * 2.4f;
            if (dash.IsActive)
            {
                Effects.Burst(Shapes.World(playerPosition, 0.8f), art.ParticleAdditive, new Color(0.45f, 0.85f, 1f, 0.8f),
                    new Color(0.8f, 0.95f, 1f, 0.5f), 3, 0.6f, 0.45f, 0.35f);
            }

            int volleys = trigger.Tick(dt, fire && !dash.IsActive, stats.FireInterval);
            for (int v = 0; v < volleys; v++)
            {
                FireVolley();
            }
        }

        /// <summary>Dashes along <paramref name="direction"/> when the dash is ready.</summary>
        public bool TryDash(Vec2 direction)
        {
            if (flow.Phase != RunPhase.Playing && flow.Phase != RunPhase.WaveCleared)
            {
                return false;
            }
            if (!dash.TryStart(direction, stats.DashCooldown, vitals))
            {
                return false;
            }
            audioDirector.Play(art.Dash, 0.7f);
            Effects.Burst(Shapes.World(playerPosition, 0.5f), art.ParticleAlpha, new Color(0.7f, 0.75f, 0.85f, 0.7f),
                new Color(0.4f, 0.45f, 0.55f, 0.4f), 14, 2.5f, 0.5f, 0.45f);
            return true;
        }

        void FireVolley()
        {
            Vector3 muzzle = player.Muzzle.position;
            Vec2 origin = Shapes.Floor(muzzle);
            foreach (Vec2 direction in Patterns.Volley(aim, stats.Multishot))
            {
                Shot shot = shotPool.Get(ShotLook.Player);
                shot.Hostile = false;
                shot.Position = origin;
                shot.Velocity = direction * stats.BulletSpeed;
                shot.Life = Tuning.BulletRange / stats.BulletSpeed;
                shot.Radius = Tuning.BulletRadius;
                shot.Damage = stats.Damage;
                shot.PierceLeft = stats.Pierce;
                PlaceShot(shot);
                shots.Add(shot);
            }
            Effects.Burst(muzzle, art.ParticleAdditive, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.5f, 0.15f), 4, 2.2f, 0.28f, 0.12f);
            cameraRig.Kick(Shapes.World(aim), 0.5f);
            if (Time.unscaledTime - lastShootSound > ShootSoundGap)
            {
                lastShootSound = Time.unscaledTime;
                audioDirector.Play(art.Shoot, 0.35f, 0.08f);
            }
        }

        void StepSpawns(float dt)
        {
            waveClock += dt;
            while (nextSpawn < plan.Spawns.Count && plan.Spawns[nextSpawn].Time <= waveClock)
            {
                Spawn(plan.Spawns[nextSpawn]);
                nextSpawn++;
            }
        }

        void Spawn(SpawnOrder order)
        {
            EnemyStats enemyStats = EnemyCatalog.Of(order.Kind);
            var agent = new EnemyAgent
            {
                Stats = enemyStats,
                Rig = Models.Enemy(art, order.Kind),
                Position = arena.Resolve(order.Position, enemyStats.Radius),
                MaxHealth = EnemyCatalog.HealthAt(order.Kind, flow.Wave),
                CircleSign = random.Next(2) == 0 ? -1f : 1f,
                WalkPhase = (float)random.NextDouble() * 6f,
            };
            agent.Health = agent.MaxHealth;
            agent.AttackTimer = enemyStats.Attack.Interval * (0.6f + (float)random.NextDouble() * 0.6f);
            agent.SecondaryTimer = enemyStats.SecondaryAttack.Interval;
            agent.Rig.Root.SetParent(fieldRoot, false);
            agent.Facing = (playerPosition - agent.Position).Normalized;
            PlaceEnemy(agent);
            enemies.Add(agent);
            Effects.Burst(Shapes.World(agent.Position, 0.2f), art.ParticleAlpha, new Color(0.33f, 0.25f, 0.18f, 0.9f),
                new Color(0.2f, 0.16f, 0.12f, 0.7f), enemyStats.IsBoss ? 40 : 12, 3f, 0.45f, 0.7f, 1.2f);
            if (enemyStats.IsBoss)
            {
                audioDirector.Play(art.BossRoar, 1f, 0f);
                cameraRig.Shake(0.6f);
                hud.Banner("THE LICH RISES", "boss", 1600);
            }
        }

        void StepEnemies(float dt)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyAgent enemy = enemies[i];
                EnemyStats s = enemy.Stats;
                if (!enemy.HasRisen)
                {
                    enemy.Rise += dt;
                    continue;
                }
                bool playerAlive = flow.Phase != RunPhase.Dying;
                Vec2 target = playerAlive ? playerPosition : enemy.Position + enemy.Facing;
                Vec2 desired = Steering.Desired(enemy.Position, target, s.PreferredRange, enemy.CircleSign);
                neighbours.Clear();
                for (int j = 0; j < enemies.Count; j++)
                {
                    if (j != i && (enemies[j].Position - enemy.Position).LengthSquared < 4f)
                    {
                        neighbours.Add(enemies[j].Position);
                    }
                }
                Vec2 push = Steering.Separation(enemy.Position, neighbours, s.Radius * 2.4f);
                bool winding = IsWindingUp(enemy);
                float speed = winding ? s.Speed * 0.25f : s.Speed;
                Vec2 velocity = (desired + push * 1.5f).ClampLength(1f) * speed + enemy.Knockback;
                enemy.Knockback = enemy.Knockback * Mathf.Exp(-dt * 10f);
                enemy.Position = arena.Resolve(enemy.Position + velocity * dt, s.Radius);
                if (desired.LengthSquared > 0.01f)
                {
                    enemy.Facing = Vec2.Lerp(enemy.Facing, (target - enemy.Position).Normalized, 1f - Mathf.Exp(-dt * 8f)).Normalized;
                }
                enemy.WalkPhase += dt * speed * 3f;

                if (playerAlive && Combat.Overlaps(enemy.Position, s.Radius, playerPosition, Tuning.PlayerRadius))
                {
                    HurtPlayer(s.ContactDamage, enemy.Position);
                }
                if (playerAlive)
                {
                    Attack(enemy, s.Attack, ref enemy.AttackTimer, ref enemy.Volley, dt);
                    Attack(enemy, s.SecondaryAttack, ref enemy.SecondaryTimer, ref enemy.SecondaryVolley, dt);
                }
            }
        }

        static bool IsWindingUp(EnemyAgent enemy) =>
            (enemy.Stats.Attack.Windup > 0f && enemy.AttackTimer <= enemy.Stats.Attack.Windup) ||
            (enemy.Stats.SecondaryAttack.Windup > 0f && enemy.SecondaryTimer <= enemy.Stats.SecondaryAttack.Windup);

        void Attack(EnemyAgent enemy, AttackPattern pattern, ref float timer, ref int volley, float dt)
        {
            if (pattern.Shape == AttackShape.None)
            {
                return;
            }
            timer -= dt;
            if (timer > 0f)
            {
                return;
            }
            timer += pattern.Interval;
            Vec2 origin = Shapes.Floor(enemy.Rig.Muzzle.position);
            ShotLook look = Look(enemy.Stats.Kind, pattern);
            foreach (Vec2 direction in pattern.Directions(playerPosition - origin, volley))
            {
                SpawnHostile(look, origin, direction * pattern.BulletSpeed);
            }
            volley++;
            if (pattern.Shape != AttackShape.Spiral || volley % 4 == 0)
            {
                audioDirector.Play(art.EnemyShoot, pattern.Shape == AttackShape.Spiral ? 0.25f : 0.5f, 0.15f);
            }
        }

        static ShotLook Look(EnemyKind kind, AttackPattern pattern)
        {
            switch (kind)
            {
                case EnemyKind.Spitter: return ShotLook.Bile;
                case EnemyKind.Bloater: return ShotLook.Ember;
                case EnemyKind.Lich: return pattern.Shape == AttackShape.Spiral ? ShotLook.Curse : ShotLook.Frost;
                default: return ShotLook.Bile;
            }
        }

        void SpawnHostile(ShotLook look, Vec2 origin, Vec2 velocity)
        {
            if (HostileShots >= MaxHostileShots)
            {
                return;
            }
            Shot shot = shotPool.Get(look);
            shot.Hostile = true;
            shot.Position = origin;
            shot.Velocity = velocity;
            shot.Life = Tuning.EnemyBulletLifetime;
            shot.Radius = Tuning.EnemyBulletRadius;
            shot.Damage = 1f;
            PlaceShot(shot);
            shots.Add(shot);
            HostileShots++;
        }

        void StepShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Position += shot.Velocity * dt;
                shot.Life -= dt;
                bool gone = shot.Life <= 0f;
                if (!gone && arena.Blocks(shot.Position, shot.Radius))
                {
                    gone = true;
                    Effects.Burst(Shapes.World(shot.Position, GunHeight), art.ParticleAdditive, Glow(shot.Look), Color.white, 4, 2f, 0.2f, 0.18f);
                }
                if (!gone)
                {
                    gone = shot.Hostile ? HitPlayer(shot) : HitEnemy(shot);
                }
                if (gone)
                {
                    RemoveShotAt(i);
                }
                else
                {
                    PlaceShot(shot);
                }
            }
        }

        bool HitPlayer(Shot shot)
        {
            if (flow.Phase == RunPhase.Dying || !Combat.Overlaps(shot.Position, shot.Radius, playerPosition, Tuning.PlayerRadius * 0.8f))
            {
                return false;
            }
            if (vitals.IsInvulnerable)
            {
                // Dashing through bullets is the point of the dash: they pass through.
                return false;
            }
            HurtPlayer(Mathf.RoundToInt(shot.Damage), shot.Position);
            return true;
        }

        bool HitEnemy(Shot shot)
        {
            // Backwards, because a killing hit removes the enemy from the list.
            for (int e = enemies.Count - 1; e >= 0; e--)
            {
                EnemyAgent enemy = enemies[e];
                if (enemy.IsDead || enemy.Rise < EnemyAgent.RiseTime * 0.5f || shot.Hit.Contains(enemy))
                {
                    continue;
                }
                if (!Combat.Overlaps(shot.Position, shot.Radius, enemy.Position, enemy.Stats.Radius))
                {
                    continue;
                }
                shot.Hit.Add(enemy);
                float damage = Combat.DamageAfterArmor(shot.Damage, enemy.Stats.Armor);
                enemy.Health -= damage;
                enemy.Flash = 1f;
                if (!enemy.Stats.IsBoss)
                {
                    enemy.Knockback += shot.Velocity.Normalized * (enemy.Stats.Kind == EnemyKind.Bloater ? 0.8f : 2.2f);
                }
                Effects.Burst(Shapes.World(shot.Position, GunHeight), art.ParticleAdditive, new Color(1f, 0.85f, 0.5f),
                    new Color(0.6f, 0.9f, 0.4f), 5, 3f, 0.22f, 0.2f);
                if (Time.unscaledTime - lastHitSound > 0.05f)
                {
                    lastHitSound = Time.unscaledTime;
                    audioDirector.Play(art.Hit, 0.45f, 0.15f);
                }
                if (enemy.IsDead)
                {
                    Kill(enemy);
                }
                if (shot.PierceLeft <= 0)
                {
                    return true;
                }
                shot.PierceLeft--;
            }
            return false;
        }

        void Kill(EnemyAgent enemy)
        {
            EnemyStats s = enemy.Stats;
            int before = board.Multiplier;
            int points = board.AddKill(s.Score);
            Vector3 world = Shapes.World(enemy.Position, 1f);
            hud.Float(world + Vector3.up * 0.8f, $"+{points}", s.IsBoss ? "big" : null);
            if (board.Multiplier > before)
            {
                hud.Float(Shapes.World(playerPosition, 2.6f), $"x{board.Multiplier} COMBO", "combo");
            }
            Color body = BodyColor(s.Kind);
            Effects.Burst(world, art.ParticleAlpha, body, new Color(0.15f, 0.12f, 0.1f, 0.9f), s.IsBoss ? 70 : 18, s.IsBoss ? 9f : 5f, s.IsBoss ? 0.7f : 0.4f, 0.8f, 1.6f);
            Effects.Burst(world, art.ParticleAdditive, new Color(0.7f, 1f, 0.6f, 0.8f), new Color(1f, 0.9f, 0.5f, 0.6f), s.IsBoss ? 40 : 8, 4f, 0.35f, 0.5f);

            for (int i = 0; i < s.Coins; i++)
            {
                DropPickup(enemy.Position, false);
            }
            if (s.IsBoss || random.NextDouble() < Tuning.HeartDropChance)
            {
                DropPickup(enemy.Position, true);
            }
            if (s.DeathRing > 0)
            {
                foreach (Vec2 direction in Patterns.Ring(s.DeathRing, (float)random.NextDouble() * Patterns.Tau))
                {
                    SpawnHostile(s.IsBoss ? ShotLook.Frost : ShotLook.Ember, enemy.Position, direction * s.DeathRingSpeed);
                }
            }
            if (s.IsBoss)
            {
                audioDirector.Play(art.BossRoar, 0.9f, 0f);
                audioDirector.Play(art.Burst, 1f, 0f);
                cameraRig.Shake(1f);
                hitStop = Mathf.Max(hitStop, 0.25f);
                hud.Banner("THE LICH FALLS", "good", 1600);
            }
            else if (s.Kind == EnemyKind.Bloater)
            {
                audioDirector.Play(art.Burst, 0.9f);
                cameraRig.Shake(0.45f);
                hitStop = Mathf.Max(hitStop, 0.06f);
            }
            else
            {
                audioDirector.Play(art.EnemyDie, 0.55f, 0.12f);
                cameraRig.Shake(0.12f);
                hitStop = Mathf.Max(hitStop, 0.025f);
            }
            enemies.Remove(enemy);
            Destroy(enemy.Rig.Root.gameObject);
        }

        void HurtPlayer(int damage, Vec2 from)
        {
            if (Invincible || !vitals.TryHurt(damage))
            {
                return;
            }
            board.BreakCombo();
            blinkTime = Tuning.HitInvulnerability;
            audioDirector.Play(art.PlayerHurt, 0.9f);
            cameraRig.Shake(0.55f);
            hitStop = Mathf.Max(hitStop, 0.09f);
            hud.Hurt(0.9f);
            Vec2 away = (playerPosition - from).Normalized;
            moveVelocity = away * 9f;
            Effects.Burst(Shapes.World(playerPosition, 1f), art.ParticleAdditive, new Color(1f, 0.3f, 0.25f), new Color(1f, 0.7f, 0.4f), 14, 4f, 0.3f, 0.4f);
            if (vitals.IsDead)
            {
                Die();
            }
        }

        void Die()
        {
            flow.Die();
            player.SetVisible(false);
            Vector3 world = Shapes.World(playerPosition, 1f);
            Effects.Burst(world, art.ParticleAlpha, new Color(0.25f, 0.3f, 0.45f), new Color(0.1f, 0.1f, 0.12f), 40, 6f, 0.5f, 1f, 1.4f);
            Effects.Burst(world, art.ParticleAdditive, new Color(1f, 0.75f, 0.4f), new Color(1f, 0.4f, 0.2f), 30, 5f, 0.4f, 0.8f);
            cameraRig.Shake(1f);
            hitStop = 0.2f;
            hud.Hurt(1f);
        }

        void DropPickup(Vec2 at, bool heart)
        {
            var pickup = new Pickup
            {
                IsHeart = heart,
                Position = at,
                Velocity = Vec2.FromAngle((float)random.NextDouble() * Patterns.Tau) * (2f + (float)random.NextDouble() * 3f),
                Life = Tuning.PickupLifetime,
                View = heart ? Models.Heart(art) : Models.Coin(art),
            };
            pickup.View.SetParent(fieldRoot, false);
            pickup.View.position = Shapes.World(at);
            pickups.Add(pickup);
        }

        void StepPickups(float dt)
        {
            bool alive = flow.Phase != RunPhase.Dying;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = pickups[i];
                pickup.Age += dt;
                pickup.Life -= dt;
                pickup.Velocity = pickup.Velocity * Mathf.Exp(-dt * 5f);
                Vec2 toPlayer = playerPosition - pickup.Position;
                float distance = toPlayer.Length;
                // Everything flies to the player once the wave is over.
                bool pulled = alive && pickup.Age > 0.35f && (distance < stats.MagnetRadius || flow.Phase == RunPhase.WaveCleared);
                if (pulled)
                {
                    pickup.Velocity = Vec2.Lerp(pickup.Velocity, toPlayer.Normalized * 14f, 1f - Mathf.Exp(-dt * 8f));
                }
                pickup.Position = arena.Resolve(pickup.Position + pickup.Velocity * dt, 0.2f);
                if (alive && pickup.Age > 0.2f && Combat.Overlaps(pickup.Position, Tuning.PickupRadius, playerPosition, Tuning.PlayerRadius))
                {
                    Collect(pickup);
                    Destroy(pickup.View.gameObject);
                    pickups.RemoveAt(i);
                }
                else if (pickup.Life <= 0f)
                {
                    Destroy(pickup.View.gameObject);
                    pickups.RemoveAt(i);
                }
            }
        }

        void Collect(Pickup pickup)
        {
            Vector3 world = Shapes.World(playerPosition, 1.8f);
            if (pickup.IsHeart)
            {
                vitals.Heal(1);
                audioDirector.Play(art.Heal, 0.8f, 0f);
                hud.Float(world, "+1 HEART", "heal");
                Effects.Burst(world, art.ParticleAdditive, new Color(1f, 0.35f, 0.4f), new Color(1f, 0.8f, 0.8f), 12, 2f, 0.3f, 0.5f);
            }
            else
            {
                board.AddCoins(1);
                audioDirector.Play(art.Coin, 0.4f, 0.1f);
                Effects.Burst(Shapes.World(pickup.Position, 0.5f), art.ParticleAdditive, new Color(1f, 0.85f, 0.35f), Color.white, 5, 1.6f, 0.2f, 0.3f);
            }
        }

        // ---- Views ----

        void UpdateViews(float dt)
        {
            Vector3 playerWorld = Shapes.World(playerPosition);
            player.Root.position = playerWorld;
            if (aim.LengthSquared > 0.01f)
            {
                player.Root.rotation = Quaternion.Slerp(player.Root.rotation, Quaternion.LookRotation(Shapes.World(aim)), 1f - Mathf.Exp(-dt * 25f));
            }
            float stride = Mathf.Clamp01(moveVelocity.Length / Tuning.PlayerSpeed);
            player.Walk(walkPhase, stride, 15f);
            player.RightArm.localEulerAngles = new Vector3(-90f, 0f, 0f);
            bool alive = flow.Phase != RunPhase.Dying && flow.Phase != RunPhase.GameOver;
            // Blink while protected after a hit (not during a dash, which has its own trail).
            bool blink = blinkTime > 0f && Mathf.Repeat(Time.time * 14f, 1f) < 0.4f;
            player.SetVisible(alive && !blink);
            player.Flash(dash.IsActive ? 0.35f : 0f, new Color(0.5f, 0.85f, 1f));
            cameraRig.Target = flow.Phase == RunPhase.Title ? Vector3.zero : playerWorld;

            foreach (EnemyAgent enemy in enemies)
            {
                enemy.Flash = Mathf.Max(enemy.Flash - dt * 9f, 0f);
                PlaceEnemy(enemy);
            }

            foreach (Pickup pickup in pickups)
            {
                pickup.View.position = Shapes.World(pickup.Position, Mathf.Sin(pickup.Age * 5f) * 0.08f);
                pickup.View.rotation = Quaternion.Euler(0f, pickup.Age * 220f, 0f);
                bool fading = pickup.Life < 2.5f && Mathf.Repeat(pickup.Life * 6f, 1f) < 0.4f;
                pickup.View.gameObject.SetActive(!fading);
            }
        }

        void PlaceEnemy(EnemyAgent enemy)
        {
            float rise = Mathf.Clamp01(enemy.Rise / EnemyAgent.RiseTime);
            float sink = (1f - rise) * (1f - rise);
            Transform root = enemy.Rig.Root;
            root.position = Shapes.World(enemy.Position, -1.6f * sink * (enemy.Stats.IsBoss ? 1.6f : 1f));
            if (enemy.Facing.LengthSquared > 0.01f)
            {
                root.rotation = Quaternion.LookRotation(Shapes.World(enemy.Facing));
            }
            float arms = enemy.Stats.Kind == EnemyKind.Lich ? 40f : enemy.Stats.Kind == EnemyKind.Bloater ? 20f : 80f;
            enemy.Rig.Walk(enemy.WalkPhase, enemy.HasRisen ? 1f : 0f, arms);
            if (enemy.Stats.Kind == EnemyKind.Lich)
            {
                Vector3 p = enemy.Rig.Body.localPosition;
                enemy.Rig.Body.localPosition = new Vector3(p.x, 0.35f + Mathf.Sin(Time.time * 2f) * 0.12f, p.z);
                enemy.Rig.Telegraph.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            }

            float windup = 0f;
            AttackPattern attack = enemy.Stats.Attack.Windup > 0f ? enemy.Stats.Attack : enemy.Stats.SecondaryAttack;
            float timer = attack == enemy.Stats.Attack ? enemy.AttackTimer : enemy.SecondaryTimer;
            if (attack.Windup > 0f && timer <= attack.Windup && enemy.HasRisen)
            {
                windup = 1f - Mathf.Clamp01(timer / attack.Windup);
            }
            if (enemy.Rig.Telegraph != null && enemy.Stats.Kind != EnemyKind.Lich)
            {
                enemy.Rig.Telegraph.localScale = Vector3.one * (1f + windup * 0.35f + Mathf.Sin(windup * 40f) * 0.04f * windup);
            }
            enemy.Rig.Flash(enemy.Flash, Color.white);
            enemy.Rig.Glow(windup, Glow(Look(enemy.Stats.Kind, attack)));
        }

        static void PlaceShot(Shot shot)
        {
            shot.View.position = Shapes.World(shot.Position, GunHeight);
            if (shot.Velocity.LengthSquared > 1e-4f)
            {
                shot.View.rotation = Quaternion.LookRotation(Shapes.World(shot.Velocity));
            }
        }

        void UpdateHud()
        {
            if (flow.Phase == RunPhase.Title)
            {
                return;
            }
            hud.SetHealth(vitals.Health, vitals.Max);
            hud.SetDash(dash.Readiness);
            hud.SetCoins(board.Coins);
            int left = plan == null ? 0 : plan.Spawns.Count - nextSpawn + enemies.Count;
            hud.SetWave(flow.Wave, left);
            hud.SetScore(board.Score, board.Best, board.Multiplier, board.ComboTimeLeft / Tuning.ComboWindow);
            EnemyAgent boss = enemies.Find(e => e.Stats.IsBoss);
            hud.SetBoss(boss?.Stats.Name, boss == null ? 0f : boss.Health / boss.MaxHealth);
            hud.SetHint(flow.Wave == 1 && flow.Phase == RunPhase.Playing && waveClock < 6f
                ? (input.UsingGamepad ? "Left stick moves, right stick aims and shoots, A dashes through bullets"
                                      : "WASD moves, mouse aims, hold the left button to shoot, Space dashes through bullets")
                : string.Empty);
        }

        static Color Glow(ShotLook look)
        {
            switch (look)
            {
                case ShotLook.Bile: return new Color(0.6f, 1f, 0.2f);
                case ShotLook.Ember: return new Color(1f, 0.5f, 0.12f);
                case ShotLook.Curse: return new Color(1f, 0.25f, 0.85f);
                case ShotLook.Frost: return new Color(0.35f, 0.85f, 1f);
                default: return new Color(1f, 0.75f, 0.3f);
            }
        }

        static Color BodyColor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner: return new Color(0.62f, 0.7f, 0.74f);
                case EnemyKind.Spitter: return new Color(0.45f, 0.36f, 0.55f);
                case EnemyKind.Bloater: return new Color(0.62f, 0.66f, 0.3f);
                case EnemyKind.Lich: return new Color(0.4f, 0.2f, 0.5f);
                default: return new Color(0.45f, 0.6f, 0.32f);
            }
        }

        // ---- Housekeeping ----

        void ResetPlayer()
        {
            stats = new PlayerStats();
            vitals = new Vitals(stats.MaxHealth);
            loadout = new Loadout();
            playerPosition = new Vec2(0f, -1f);
            moveVelocity = Vec2.Zero;
            aim = new Vec2(0f, 1f);
            trigger.Reset();
            blinkTime = 0f;
            plan = null;
            nextSpawn = 0;
            waveClock = 0f;
            player.SetVisible(true);
            player.Root.position = Shapes.World(playerPosition);
            player.Root.rotation = Quaternion.identity;
        }

        void ClearField()
        {
            foreach (EnemyAgent enemy in enemies)
            {
                Destroy(enemy.Rig.Root.gameObject);
            }
            enemies.Clear();
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                RemoveShotAt(i);
            }
            foreach (Pickup pickup in pickups)
            {
                Destroy(pickup.View.gameObject);
            }
            pickups.Clear();
            HostileShots = 0;
        }

        void ClearHostileShots(bool sparkle)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                if (!shots[i].Hostile)
                {
                    continue;
                }
                if (sparkle)
                {
                    Effects.Burst(Shapes.World(shots[i].Position, GunHeight), art.ParticleAdditive, Glow(shots[i].Look), Color.white, 2, 1f, 0.2f, 0.3f);
                }
                RemoveShotAt(i);
            }
        }

        void RemoveShotAt(int index)
        {
            Shot shot = shots[index];
            if (shot.Hostile)
            {
                HostileShots--;
            }
            shots.RemoveAt(index);
            shotPool.Release(shot);
        }

        // ---- Hooks for tests and screenshots ----

        /// <summary>Lays every enemy of the wave to rest and skips the rest of its spawns.</summary>
        public void ClearWaveNow()
        {
            if (plan != null)
            {
                nextSpawn = plan.Spawns.Count;
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                enemies[i].Health = 0f;
                Kill(enemies[i]);
            }
        }

        /// <summary>Spawns one enemy of a kind at a point (already risen).</summary>
        public EnemyAgent SpawnNow(EnemyKind kind, Vec2 at)
        {
            Spawn(new SpawnOrder(kind, 0f, at.Angle));
            EnemyAgent agent = enemies[enemies.Count - 1];
            agent.Position = arena.Resolve(at, agent.Stats.Radius);
            agent.Rise = EnemyAgent.RiseTime;
            agent.Facing = (playerPosition - agent.Position).Normalized;
            PlaceEnemy(agent);
            return agent;
        }

        /// <summary>Takes the remaining health away in one hit.</summary>
        public void KillPlayerNow()
        {
            bool wasInvincible = Invincible;
            Invincible = false;
            vitals.Tick(Tuning.HitInvulnerability + Tuning.DashInvulnerability);
            HurtPlayer(vitals.Health, playerPosition + new Vec2(0f, 1f));
            Invincible = wasInvincible;
        }

        public void PlacePlayer(Vec2 at, Vec2 facing)
        {
            playerPosition = arena.Resolve(at, Tuning.PlayerRadius);
            aim = facing.Normalized;
            ScriptedAim = aim;
            player.Root.position = Shapes.World(playerPosition);
            player.Root.rotation = Quaternion.LookRotation(Shapes.World(aim));
        }

        public int PickupCount => pickups.Count;

        /// <summary>Distance from a point to the closest hostile bullet (for the soak-test bot).</summary>
        public float NearestHostileShot(Vec2 at)
        {
            float best = float.MaxValue;
            foreach (Shot shot in shots)
            {
                if (shot.Hostile)
                {
                    best = Mathf.Min(best, (shot.Position - at).Length);
                }
            }
            return best;
        }
    }
}
