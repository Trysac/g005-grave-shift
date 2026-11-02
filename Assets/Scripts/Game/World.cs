using System.Collections.Generic;
using GraveShift.Core;
using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>One of the dead on the field: its rules state from the core plus its model.</summary>
    public sealed class EnemyAgent
    {
        public const float RiseTime = 0.7f;

        public EnemyStats Stats;
        public CharacterRig Rig;
        public Vec2 Position;
        public Vec2 Facing = new Vec2(0f, -1f);
        public float Health;
        public float MaxHealth;
        public float Rise;
        public float AttackTimer;
        public float SecondaryTimer;
        public int Volley;
        public int SecondaryVolley;
        public float WalkPhase;
        public float CircleSign = 1f;
        public float Flash;
        public Vec2 Knockback;

        public bool HasRisen => Rise >= RiseTime;
        public bool IsDead => Health <= 0f;
    }

    public enum ShotLook
    {
        Player,
        Bile,
        Ember,
        Curse,
        Frost,
    }

    /// <summary>A bullet in flight; hostile ones hurt the player, the others hurt the dead.</summary>
    public sealed class Shot
    {
        public ShotLook Look;
        public bool Hostile;
        public Vec2 Position;
        public Vec2 Velocity;
        public float Life;
        public float Radius;
        public float Damage;
        public int PierceLeft;
        public Transform View;
        public readonly List<EnemyAgent> Hit = new List<EnemyAgent>();
    }

    public sealed class Pickup
    {
        public bool IsHeart;
        public Vec2 Position;
        public Vec2 Velocity;
        public float Life;
        public float Age;
        public Transform View;
    }

    /// <summary>Recycles bullet models: a bullet hell spawns hundreds a minute.</summary>
    public sealed class ShotPool
    {
        readonly Dictionary<ShotLook, Stack<Transform>> free = new Dictionary<ShotLook, Stack<Transform>>();
        readonly Dictionary<ShotLook, Material> cores = new Dictionary<ShotLook, Material>();
        readonly Dictionary<ShotLook, Material> glows = new Dictionary<ShotLook, Material>();
        readonly Stack<Shot> shots = new Stack<Shot>();
        readonly Transform root;

        public ShotPool(GameArt art, Transform root)
        {
            this.root = root;
            Add(ShotLook.Player, art.BulletPlayer, new Color(1f, 0.65f, 0.25f, 0.55f));
            Add(ShotLook.Bile, art.BulletBile, new Color(0.55f, 1f, 0.15f, 0.6f));
            Add(ShotLook.Ember, art.BulletEmber, new Color(1f, 0.45f, 0.1f, 0.6f));
            Add(ShotLook.Curse, art.BulletCurse, new Color(1f, 0.2f, 0.85f, 0.6f));
            Add(ShotLook.Frost, art.BulletFrost, new Color(0.3f, 0.85f, 1f, 0.6f));
        }

        void Add(ShotLook look, Material core, Color glow)
        {
            free[look] = new Stack<Transform>();
            cores[look] = core;
            glows[look] = Shapes.Tinted(glow);
        }

        public Shot Get(ShotLook look)
        {
            Shot shot = shots.Count > 0 ? shots.Pop() : new Shot();
            shot.Look = look;
            shot.Hit.Clear();
            shot.View = free[look].Count > 0 ? free[look].Pop() : Create(look);
            shot.View.gameObject.SetActive(true);
            return shot;
        }

        public void Release(Shot shot)
        {
            shot.View.gameObject.SetActive(false);
            free[shot.Look].Push(shot.View);
            shot.View = null;
            shots.Push(shot);
        }

        Transform Create(ShotLook look)
        {
            var view = new GameObject(look + " shot").transform;
            view.SetParent(root, false);
            bool player = look == ShotLook.Player;
            Vector3 core = player ? new Vector3(0.14f, 0.14f, 0.5f) : Vector3.one * 0.38f;
            Shapes.Part("Core", view, PrimitiveType.Sphere, cores[look], Vector3.zero, Vector3.zero, core, shadows: false);
            Shapes.Glow(view, glows[look], player ? 0.8f : 1.25f, -0.75f);
            return view;
        }
    }
}
