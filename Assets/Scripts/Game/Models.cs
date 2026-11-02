using GraveShift.Core;
using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>A built character: the parts its animation moves and a way to flash it white.</summary>
    public sealed class CharacterRig
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static MaterialPropertyBlock block;

        public Transform Root;
        public Transform Body;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform LeftArm;
        public Transform RightArm;
        /// <summary>Where bullets leave from.</summary>
        public Transform Muzzle;
        /// <summary>The part that swells or glows while an attack winds up.</summary>
        public Transform Telegraph;
        public Renderer[] Renderers;
        public Renderer[] TelegraphRenderers = new Renderer[0];
        public float BaseHeight;
        float flash = -1f;

        /// <summary>Tints every part towards white; 0 clears it.</summary>
        public void Flash(float amount, Color color)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, flash))
            {
                return;
            }
            flash = amount;
            block ??= new MaterialPropertyBlock();
            foreach (Renderer renderer in Renderers)
            {
                if (renderer == null || renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty(EmissionId))
                {
                    continue;
                }
                if (amount <= 0f)
                {
                    renderer.SetPropertyBlock(null);
                }
                else
                {
                    Color baseEmission = renderer.sharedMaterial.GetColor(EmissionId);
                    block.SetColor(EmissionId, Color.Lerp(baseEmission, color, amount));
                    renderer.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>Makes only the telegraph parts glow brighter in <paramref name="color"/> (an attack is coming).</summary>
        public void Glow(float amount, Color color)
        {
            if (amount <= 0f)
            {
                return;
            }
            block ??= new MaterialPropertyBlock();
            foreach (Renderer renderer in TelegraphRenderers)
            {
                Color baseEmission = renderer.sharedMaterial.GetColor(EmissionId);
                block.SetColor(EmissionId, baseEmission + color * (amount * 3f));
                renderer.SetPropertyBlock(block);
            }
            flash = -1f;
        }

        public void SetVisible(bool visible)
        {
            foreach (Renderer renderer in Renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = visible;
                }
            }
        }

        /// <summary>Swings legs and arms; <paramref name="stride"/> is 0 standing still, 1 at full speed.</summary>
        public void Walk(float phase, float stride, float armsForward)
        {
            float swing = Mathf.Sin(phase) * 35f * stride;
            if (LeftLeg != null) LeftLeg.localEulerAngles = new Vector3(swing, 0f, 0f);
            if (RightLeg != null) RightLeg.localEulerAngles = new Vector3(-swing, 0f, 0f);
            if (LeftArm != null) LeftArm.localEulerAngles = new Vector3(-armsForward - swing * 0.4f, 0f, 0f);
            if (RightArm != null) RightArm.localEulerAngles = new Vector3(-armsForward + swing * 0.4f, 0f, 0f);
            if (Body != null)
            {
                Vector3 p = Body.localPosition;
                Body.localPosition = new Vector3(p.x, BaseHeight + Mathf.Abs(Mathf.Cos(phase)) * 0.07f * stride, p.z);
            }
        }
    }

    /// <summary>The low-poly models: the gravekeeper and every kind of the dead.</summary>
    public static class Models
    {
        public static CharacterRig Player(GameArt art)
        {
            var rig = new CharacterRig { Root = new GameObject("Gravekeeper").transform };
            Shapes.Shadow(rig.Root, 0.45f);
            rig.Body = Pivot("Body", rig.Root, Vector3.zero);
            rig.BaseHeight = 0f;
            rig.LeftLeg = Limb("Left leg", rig.Body, new Vector3(-0.15f, 0.55f, 0f), art.Hat, new Vector3(0.18f, 0.55f, 0.2f));
            rig.RightLeg = Limb("Right leg", rig.Body, new Vector3(0.15f, 0.55f, 0f), art.Hat, new Vector3(0.18f, 0.55f, 0.2f));
            Shapes.Part("Coat", rig.Body, Shapes.Prism(6, 0.4f, 0.27f, 0.75f, 0f, 1), art.Coat, new Vector3(0f, 0.42f, 0f), Vector3.zero, Vector3.one);
            Shapes.Part("Scarf", rig.Body, PrimitiveType.Cylinder, art.WalkerShirt, new Vector3(0f, 1.17f, 0f), Vector3.zero, new Vector3(0.48f, 0.05f, 0.48f));
            Shapes.Part("Head", rig.Body, PrimitiveType.Sphere, art.Skin, new Vector3(0f, 1.38f, 0f), Vector3.zero, new Vector3(0.38f, 0.4f, 0.38f));
            Shapes.Part("Brim", rig.Body, PrimitiveType.Cylinder, art.Hat, new Vector3(0f, 1.52f, 0f), Vector3.zero, new Vector3(0.8f, 0.025f, 0.8f));
            Shapes.Part("Crown", rig.Body, PrimitiveType.Cylinder, art.Hat, new Vector3(0f, 1.66f, 0f), Vector3.zero, new Vector3(0.42f, 0.13f, 0.42f));
            Shapes.Part("Band", rig.Body, PrimitiveType.Cylinder, art.Gold, new Vector3(0f, 1.57f, 0f), Vector3.zero, new Vector3(0.43f, 0.025f, 0.43f));
            rig.RightArm = Limb("Gun arm", rig.Body, new Vector3(0.32f, 1.1f, 0f), art.Coat, new Vector3(0.15f, 0.42f, 0.15f));
            rig.LeftArm = Limb("Lantern arm", rig.Body, new Vector3(-0.32f, 1.1f, 0f), art.Coat, new Vector3(0.15f, 0.42f, 0.15f));
            // The gun points along the arm, which aims forward.
            Shapes.Part("Gun", rig.RightArm, PrimitiveType.Cube, art.Gun, new Vector3(0f, -0.55f, 0.05f), Vector3.zero, new Vector3(0.12f, 0.4f, 0.15f));
            rig.Muzzle = Pivot("Muzzle", rig.RightArm, new Vector3(0f, -0.8f, 0.05f));
            Transform lantern = Shapes.Part("Lantern", rig.LeftArm, PrimitiveType.Cube, art.LanternGlow, new Vector3(0f, -0.5f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.18f, 0.22f, 0.18f), shadows: false);
            var light = new GameObject("Lantern light").AddComponent<Light>();
            light.transform.SetParent(lantern, false);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.45f);
            light.range = 7.5f;
            light.intensity = 1.8f;
            light.shadows = LightShadows.None;
            rig.Renderers = rig.Root.GetComponentsInChildren<Renderer>();
            return rig;
        }

        public static CharacterRig Enemy(GameArt art, EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner: return Zombie(art, "Ghoul", art.RunnerSkin, art.Trousers, art.Trousers, 0.85f, 28f);
                case EnemyKind.Spitter: return Spitter(art);
                case EnemyKind.Bloater: return Bloater(art);
                case EnemyKind.Lich: return Lich(art);
                default: return Zombie(art, "Walker", art.WalkerSkin, art.WalkerShirt, art.Trousers, 1f, 4f);
            }
        }

        static CharacterRig Zombie(GameArt art, string name, Material skin, Material shirt, Material trousers, float scale, float hunch)
        {
            var rig = new CharacterRig { Root = new GameObject(name).transform };
            Shapes.Shadow(rig.Root, 0.45f * scale);
            rig.Body = Pivot("Body", rig.Root, Vector3.zero);
            rig.Body.localScale = Vector3.one * scale;
            rig.LeftLeg = Limb("Left leg", rig.Body, new Vector3(-0.16f, 0.6f, 0f), trousers, new Vector3(0.2f, 0.6f, 0.22f));
            rig.RightLeg = Limb("Right leg", rig.Body, new Vector3(0.16f, 0.6f, 0f), trousers, new Vector3(0.2f, 0.6f, 0.22f));
            Transform torso = Pivot("Torso", rig.Body, new Vector3(0f, 0.6f, 0f));
            torso.localEulerAngles = new Vector3(hunch, 0f, 0f);
            Shapes.Part("Chest", torso, PrimitiveType.Cube, shirt, new Vector3(0f, 0.33f, 0f), new Vector3(0f, 0f, 3f), new Vector3(0.55f, 0.62f, 0.32f));
            Shapes.Part("Head", torso, PrimitiveType.Cube, skin, new Vector3(0.03f, 0.85f, 0.05f), new Vector3(8f, 6f, -7f), new Vector3(0.38f, 0.38f, 0.38f));
            Shapes.Part("Left eye", torso, PrimitiveType.Cube, art.EyeGlow, new Vector3(-0.07f, 0.88f, 0.24f), Vector3.zero, new Vector3(0.07f, 0.05f, 0.03f), shadows: false);
            Shapes.Part("Right eye", torso, PrimitiveType.Cube, art.EyeGlow, new Vector3(0.12f, 0.88f, 0.24f), Vector3.zero, new Vector3(0.07f, 0.05f, 0.03f), shadows: false);
            rig.LeftArm = Limb("Left arm", torso, new Vector3(-0.35f, 0.58f, 0f), skin, new Vector3(0.13f, 0.55f, 0.13f));
            rig.RightArm = Limb("Right arm", torso, new Vector3(0.35f, 0.58f, 0f), skin, new Vector3(0.13f, 0.55f, 0.13f));
            rig.Muzzle = Pivot("Mouth", torso, new Vector3(0f, 0.8f, 0.3f));
            rig.Renderers = rig.Root.GetComponentsInChildren<Renderer>();
            return rig;
        }

        static CharacterRig Spitter(GameArt art)
        {
            CharacterRig rig = Zombie(art, "Spitter", art.SpitterBody, art.SpitterBody, art.Trousers, 1.12f, 10f);
            Transform torso = rig.Body.Find("Torso");
            rig.Telegraph = Pivot("Bile", torso, new Vector3(0f, 0.55f, 0.2f));
            Shapes.Part("Bile sac", rig.Telegraph, PrimitiveType.Sphere, art.SpitterMouth, Vector3.zero, Vector3.zero, new Vector3(0.36f, 0.32f, 0.22f), shadows: false);
            Shapes.Part("Jaw", torso, PrimitiveType.Cube, art.SpitterMouth, new Vector3(0.03f, 0.72f, 0.22f), Vector3.zero, new Vector3(0.22f, 0.08f, 0.06f), shadows: false);
            rig.Renderers = rig.Root.GetComponentsInChildren<Renderer>();
            rig.TelegraphRenderers = rig.Telegraph.GetComponentsInChildren<Renderer>();
            return rig;
        }

        static CharacterRig Bloater(GameArt art)
        {
            var rig = new CharacterRig { Root = new GameObject("Bloater").transform };
            Shapes.Shadow(rig.Root, 0.85f);
            rig.Body = Pivot("Body", rig.Root, Vector3.zero);
            rig.LeftLeg = Limb("Left leg", rig.Body, new Vector3(-0.3f, 0.4f, 0f), art.Trousers, new Vector3(0.24f, 0.4f, 0.24f));
            rig.RightLeg = Limb("Right leg", rig.Body, new Vector3(0.3f, 0.4f, 0f), art.Trousers, new Vector3(0.24f, 0.4f, 0.24f));
            rig.Telegraph = Pivot("Belly", rig.Body, new Vector3(0f, 1f, 0f));
            Shapes.Part("Gut", rig.Telegraph, Shapes.Blob(4, 8, 0.1f, 4), art.BloaterBody, Vector3.zero, Vector3.zero, new Vector3(0.82f, 0.72f, 0.78f));
            var random = new System.Random(5);
            for (int i = 0; i < 7; i++)
            {
                Vector3 direction = Quaternion.Euler((float)random.NextDouble() * 120f - 40f, i * 51f, 0f) * Vector3.forward;
                Shapes.Part("Pustule", rig.Telegraph, PrimitiveType.Sphere, art.Pustule, Vector3.Scale(direction, new Vector3(0.78f, 0.68f, 0.74f)),
                    Vector3.zero, Vector3.one * (0.14f + (float)random.NextDouble() * 0.1f), shadows: false);
            }
            Shapes.Part("Head", rig.Body, PrimitiveType.Cube, art.WalkerSkin, new Vector3(0f, 1.78f, 0.1f), new Vector3(10f, 0f, 0f), new Vector3(0.34f, 0.3f, 0.34f));
            Shapes.Part("Left eye", rig.Body, PrimitiveType.Cube, art.EyeGlow, new Vector3(-0.07f, 1.8f, 0.28f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.03f), shadows: false);
            Shapes.Part("Right eye", rig.Body, PrimitiveType.Cube, art.EyeGlow, new Vector3(0.08f, 1.8f, 0.28f), Vector3.zero, new Vector3(0.06f, 0.05f, 0.03f), shadows: false);
            rig.LeftArm = Limb("Left arm", rig.Body, new Vector3(-0.8f, 1.25f, 0f), art.WalkerSkin, new Vector3(0.16f, 0.5f, 0.16f));
            rig.RightArm = Limb("Right arm", rig.Body, new Vector3(0.8f, 1.25f, 0f), art.WalkerSkin, new Vector3(0.16f, 0.5f, 0.16f));
            rig.Muzzle = rig.Telegraph;
            rig.Renderers = rig.Root.GetComponentsInChildren<Renderer>();
            rig.TelegraphRenderers = System.Array.FindAll(rig.Telegraph.GetComponentsInChildren<Renderer>(), r => r.sharedMaterial == art.Pustule);
            return rig;
        }

        static CharacterRig Lich(GameArt art)
        {
            var rig = new CharacterRig { Root = new GameObject("Lich").transform };
            Shapes.Shadow(rig.Root, 1.1f);
            rig.Body = Pivot("Body", rig.Root, new Vector3(0f, 0.35f, 0f));
            rig.BaseHeight = 0.35f;
            Shapes.Part("Robe", rig.Body, Shapes.Prism(7, 0.95f, 0.38f, 1.9f, 0.08f, 9), art.LichRobe, Vector3.zero, Vector3.zero, Vector3.one);
            Shapes.Part("Mantle", rig.Body, Shapes.Prism(7, 0.62f, 0.3f, 0.35f, 0.1f, 10), art.LichRobe, new Vector3(0f, 1.6f, 0f), Vector3.zero, Vector3.one);
            Shapes.Part("Skull", rig.Body, PrimitiveType.Sphere, art.Bone, new Vector3(0f, 2.15f, 0.05f), Vector3.zero, new Vector3(0.5f, 0.55f, 0.5f));
            Shapes.Part("Jaw", rig.Body, PrimitiveType.Cube, art.Bone, new Vector3(0f, 1.95f, 0.12f), Vector3.zero, new Vector3(0.3f, 0.12f, 0.28f));
            Shapes.Part("Left eye", rig.Body, PrimitiveType.Sphere, art.LichOrb, new Vector3(-0.1f, 2.2f, 0.24f), Vector3.zero, Vector3.one * 0.1f, shadows: false);
            Shapes.Part("Right eye", rig.Body, PrimitiveType.Sphere, art.LichOrb, new Vector3(0.1f, 2.2f, 0.24f), Vector3.zero, Vector3.one * 0.1f, shadows: false);
            Mesh spike = Shapes.Prism(4, 0.06f, 0f, 0.3f);
            for (int i = 0; i < 6; i++)
            {
                Transform crown = Pivot("Crown", rig.Body, new Vector3(0f, 2.38f, 0f));
                crown.localEulerAngles = new Vector3(0f, i * 60f, 0f);
                Shapes.Part("Spike", crown, spike, art.Gold, new Vector3(0f, 0f, 0.2f), new Vector3(-15f, 0f, 0f), Vector3.one);
            }
            rig.LeftArm = Limb("Left arm", rig.Body, new Vector3(-0.55f, 1.7f, 0f), art.LichRobe, new Vector3(0.2f, 0.7f, 0.2f));
            rig.RightArm = Limb("Right arm", rig.Body, new Vector3(0.55f, 1.7f, 0f), art.LichRobe, new Vector3(0.2f, 0.7f, 0.2f));
            rig.Telegraph = Pivot("Orbs", rig.Body, new Vector3(0f, 1.1f, 0f));
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f * Mathf.Deg2Rad;
                Shapes.Part("Orb", rig.Telegraph, PrimitiveType.Sphere, art.LichOrb, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.35f,
                    Vector3.zero, Vector3.one * 0.3f, shadows: false);
            }
            rig.Muzzle = Pivot("Heart", rig.Body, new Vector3(0f, 1.1f, 0f));
            rig.Renderers = rig.Root.GetComponentsInChildren<Renderer>();
            rig.TelegraphRenderers = rig.Telegraph.GetComponentsInChildren<Renderer>();
            return rig;
        }

        public static Transform Coin(GameArt art)
        {
            var root = new GameObject("Soul coin").transform;
            Shapes.Shadow(root, 0.2f);
            Shapes.Part("Coin", root, PrimitiveType.Cylinder, art.Gold, new Vector3(0f, 0.45f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.36f, 0.04f, 0.36f), shadows: false);
            return root;
        }

        public static Transform Heart(GameArt art)
        {
            var root = new GameObject("Heart").transform;
            Shapes.Shadow(root, 0.25f);
            Transform heart = Pivot("Shape", root, new Vector3(0f, 0.55f, 0f));
            Shapes.Part("Left lobe", heart, PrimitiveType.Sphere, art.Heart, new Vector3(-0.1f, 0.06f, 0f), Vector3.zero, new Vector3(0.26f, 0.26f, 0.16f), shadows: false);
            Shapes.Part("Right lobe", heart, PrimitiveType.Sphere, art.Heart, new Vector3(0.1f, 0.06f, 0f), Vector3.zero, new Vector3(0.26f, 0.26f, 0.16f), shadows: false);
            Shapes.Part("Point", heart, PrimitiveType.Cube, art.Heart, new Vector3(0f, -0.06f, 0f), new Vector3(0f, 0f, 45f), new Vector3(0.24f, 0.24f, 0.15f), shadows: false);
            return root;
        }

        static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        /// <summary>A limb hanging from a joint, so rotating the joint swings it.</summary>
        static Transform Limb(string name, Transform parent, Vector3 joint, Material material, Vector3 size)
        {
            Transform pivot = Pivot(name, parent, joint);
            Shapes.Part(name, pivot, PrimitiveType.Cube, material, new Vector3(0f, -size.y / 2f, 0f), Vector3.zero, size);
            return pivot;
        }
    }
}
