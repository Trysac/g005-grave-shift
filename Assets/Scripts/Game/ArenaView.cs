using GraveShift.Core;
using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>Builds the graveyard: mossy ground, a stone wall with iron railings, the graves the
    /// core uses as cover, lanterns and dead trees outside the wall.</summary>
    public static class ArenaView
    {
        public static Transform Build(GameArt art, Arena arena)
        {
            var root = new GameObject("Graveyard").transform;
            var random = new System.Random(7);

            Shapes.Part("Outer ground", root, PrimitiveType.Cylinder, art.GroundOuter, new Vector3(0f, -0.12f, 0f),
                Vector3.zero, new Vector3(80f, 0.1f, 80f));
            Shapes.Part("Ground", root, PrimitiveType.Cylinder, art.Ground, new Vector3(0f, -0.05f, 0f),
                Vector3.zero, new Vector3(arena.Radius * 2f + 1.2f, 0.05f, arena.Radius * 2f + 1.2f));

            // Worn dirt patches and flagstones.
            for (int i = 0; i < 26; i++)
            {
                Vec2 at = RandomPoint(random, arena.Radius - 1f);
                float size = Range(random, 0.6f, 1.6f);
                Shapes.Part("Dirt", root, PrimitiveType.Cylinder, art.Dirt, Shapes.World(at, -0.02f),
                    new Vector3(0f, Range(random, 0f, 180f), 0f), new Vector3(size * Range(random, 1f, 1.8f), 0.02f, size), shadows: false);
            }
            for (int i = 0; i < 18; i++)
            {
                float angle = Patterns.Tau * i / 18f + 0.1f;
                Vec2 at = Vec2.FromAngle(angle) * Range(random, 1.5f, 2.6f);
                Shapes.Part("Flagstone", root, PrimitiveType.Cube, art.StoneDark, Shapes.World(at, 0f),
                    new Vector3(0f, angle * Mathf.Rad2Deg + Range(random, -15f, 15f), 0f), new Vector3(0.9f, 0.05f, 0.6f), shadows: false);
            }

            // Tufts of grass.
            Mesh tuft = Shapes.Prism(4, 0.12f, 0f, 0.35f, 0.3f, 3);
            for (int i = 0; i < 70; i++)
            {
                Vec2 at = RandomPoint(random, arena.Radius - 0.4f);
                if (arena.Blocks(at, 0.4f))
                {
                    continue;
                }
                Shapes.Part("Grass", root, tuft, art.Moss, Shapes.World(at),
                    new Vector3(Range(random, -10f, 10f), Range(random, 0f, 360f), 0f), Vector3.one * Range(random, 0.7f, 1.4f), shadows: false);
            }

            int index = 0;
            foreach (Obstacle grave in arena.Obstacles)
            {
                Grave(art, root, grave, index++, random);
            }

            Wall(art, root, arena.Radius + 0.35f);

            for (int i = 0; i < 4; i++)
            {
                Lantern(art, root, Vec2.FromAngle(Patterns.Tau * i / 4f + Patterns.Tau / 8f) * (arena.Radius - 0.7f));
            }

            for (int i = 0; i < 16; i++)
            {
                float angle = Patterns.Tau * i / 16f + Range(random, -0.1f, 0.1f);
                Tree(art, root, Vec2.FromAngle(angle) * Range(random, arena.Radius + 2.5f, arena.Radius + 7f), random);
            }
            return root;
        }

        static void Grave(GameArt art, Transform root, Obstacle grave, int index, System.Random random)
        {
            var host = new GameObject("Grave").transform;
            host.SetParent(root, false);
            host.localPosition = Shapes.World(grave.Center);
            // Face the stones towards the centre, with a little lean.
            float yaw = Mathf.Atan2(-grave.Center.X, -grave.Center.Y) * Mathf.Rad2Deg;
            host.localEulerAngles = new Vector3(Range(random, -4f, 4f), yaw + Range(random, -12f, 12f), Range(random, -5f, 5f));
            Material stone = index % 3 == 1 ? art.StoneDark : art.Stone;
            float r = grave.Radius;
            switch (index % 4)
            {
                case 0: // rounded headstone
                    Shapes.Part("Slab", host, PrimitiveType.Cube, stone, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(r * 1.7f, 1.1f, 0.3f));
                    Shapes.Part("Top", host, PrimitiveType.Cylinder, stone, new Vector3(0f, 1.1f, 0f), new Vector3(90f, 0f, 0f), new Vector3(r * 1.7f, 0.15f, r * 1.7f));
                    break;
                case 1: // cross
                    Shapes.Part("Post", host, PrimitiveType.Cube, stone, new Vector3(0f, 0.8f, 0f), Vector3.zero, new Vector3(0.28f, 1.6f, 0.28f));
                    Shapes.Part("Arm", host, PrimitiveType.Cube, stone, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(1f, 0.26f, 0.28f));
                    Shapes.Part("Base", host, PrimitiveType.Cube, art.StoneDark, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(r * 1.6f, 0.24f, r * 1.6f));
                    break;
                case 2: // obelisk
                    Shapes.Part("Obelisk", host, Shapes.Prism(4, r * 0.75f, r * 0.35f, 1.9f, 0f, index), stone, Vector3.zero, Vector3.zero, Vector3.one);
                    Shapes.Part("Tip", host, Shapes.Prism(4, r * 0.38f, 0f, 0.35f, 0f, index), stone, new Vector3(0f, 1.9f, 0f), Vector3.zero, Vector3.one);
                    break;
                default: // broken, mossy slab
                    Shapes.Part("Slab", host, PrimitiveType.Cube, stone, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0f, 8f), new Vector3(r * 1.7f, 0.8f, 0.32f));
                    Shapes.Part("Moss", host, PrimitiveType.Cube, art.Moss, new Vector3(0.05f, 0.8f, 0f), new Vector3(0f, 0f, 8f), new Vector3(r * 1.5f, 0.07f, 0.36f));
                    break;
            }
            // A dirt mound in front of every stone.
            Shapes.Part("Mound", host, Shapes.Prism(8, 0.62f, 0.4f, 0.14f, 0.08f, index), art.Dirt, new Vector3(0f, 0f, 0.8f),
                Vector3.zero, new Vector3(0.75f, 1f, 1.1f));
        }

        static void Wall(GameArt art, Transform root, float radius)
        {
            const int segments = 40;
            float chord = 2f * radius * Mathf.Sin(Mathf.PI / segments);
            Mesh spike = Shapes.Prism(4, 0.05f, 0f, 0.2f);
            for (int i = 0; i < segments; i++)
            {
                float angle = Patterns.Tau * (i + 0.5f) / segments;
                Vec2 at = Vec2.FromAngle(angle) * radius;
                float yaw = -angle * Mathf.Rad2Deg + 90f;
                Shapes.Part("Wall", root, PrimitiveType.Cube, i % 2 == 0 ? art.Stone : art.StoneDark, Shapes.World(at, 0.25f),
                    new Vector3(0f, yaw, 0f), new Vector3(chord + 0.02f, 0.5f, 0.55f));
                Vec2 post = Vec2.FromAngle(Patterns.Tau * i / segments) * radius;
                Shapes.Part("Railing", root, PrimitiveType.Cylinder, art.Iron, Shapes.World(post, 0.95f), Vector3.zero, new Vector3(0.07f, 0.45f, 0.07f));
                Shapes.Part("Spike", root, spike, art.Iron, Shapes.World(post, 1.4f), Vector3.zero, Vector3.one, shadows: false);
                Shapes.Part("Rail", root, PrimitiveType.Cube, art.Iron, Shapes.World(at, 1.25f), new Vector3(0f, yaw, 0f), new Vector3(chord, 0.05f, 0.05f), shadows: false);
            }
        }

        static void Lantern(GameArt art, Transform root, Vec2 at)
        {
            var host = new GameObject("Lantern").transform;
            host.SetParent(root, false);
            host.localPosition = Shapes.World(at);
            Shapes.Part("Pole", host, PrimitiveType.Cylinder, art.Iron, new Vector3(0f, 1.1f, 0f), Vector3.zero, new Vector3(0.1f, 1.1f, 0.1f));
            Shapes.Part("Cage", host, PrimitiveType.Cube, art.Iron, new Vector3(0f, 2.3f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.36f, 0.42f, 0.36f));
            Shapes.Part("Flame", host, PrimitiveType.Cube, art.LanternGlow, new Vector3(0f, 2.3f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.28f, 0.34f, 0.28f), shadows: false);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(host, false);
            light.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.range = 6.5f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        static void Tree(GameArt art, Transform root, Vec2 at, System.Random random)
        {
            var host = new GameObject("Dead tree").transform;
            host.SetParent(root, false);
            host.localPosition = Shapes.World(at, -0.1f);
            host.localEulerAngles = new Vector3(0f, Range(random, 0f, 360f), 0f);
            float height = Range(random, 2.4f, 4f);
            Shapes.Part("Trunk", host, Shapes.Prism(5, 0.28f, 0.12f, height, 0.15f, random.Next()), art.Wood, Vector3.zero, Vector3.zero, Vector3.one);
            for (int i = 0; i < 4; i++)
            {
                float y = height * Range(random, 0.45f, 0.9f);
                Shapes.Part("Branch", host, Shapes.Prism(4, 0.08f, 0.02f, Range(random, 0.8f, 1.5f), 0.1f, random.Next()), art.Wood,
                    new Vector3(0f, y, 0f), new Vector3(Range(random, 35f, 70f), i * 90f + Range(random, -25f, 25f), 0f), Vector3.one);
            }
        }

        static Vec2 RandomPoint(System.Random random, float radius)
        {
            float r = radius * Mathf.Sqrt((float)random.NextDouble());
            return Vec2.FromAngle((float)random.NextDouble() * Patterns.Tau) * r;
        }

        static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
