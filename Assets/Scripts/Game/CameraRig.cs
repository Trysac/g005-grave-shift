using UnityEngine;

namespace GraveShift.Game
{
    /// <summary>
    /// A top-down view tilted towards the player that drifts after them (but stays mostly over the
    /// arena, so the edge you are fleeing towards is always in sight), with trauma-based shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        const float Pitch = 58f;
        const float FollowShare = 0.45f;
        // Half of the floor area that must fit on screen around the focus point.
        const float HalfWidth = 9.5f;
        const float HalfDepth = 7.2f;

        Camera view;
        float aspect = -1f;
        float distance = 22f;
        float trauma;
        Vector3 focus;
        float kick;
        Vector3 kickDirection;

        /// <summary>The point the camera wants to look at (usually the player).</summary>
        public Vector3 Target { get; set; }

        /// <summary>A slow orbit for the title screen; 0 keeps the camera still.</summary>
        public float Drift { get; set; }

        void Awake()
        {
            view = GetComponent<Camera>();
            Frame();
        }

        /// <summary>Adds screen shake; 1 is the strongest.</summary>
        public void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        /// <summary>A small push opposite to a shot, for recoil.</summary>
        public void Kick(Vector3 direction, float amount)
        {
            kickDirection = direction.normalized;
            kick = Mathf.Max(kick, amount);
        }

        /// <summary>Jumps straight to the target (on restart) instead of gliding there.</summary>
        public void Snap()
        {
            focus = Target * FollowShare;
            trauma = 0f;
            kick = 0f;
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(aspect, view.aspect))
            {
                Frame();
            }
            focus = Vector3.Lerp(focus, Target * FollowShare, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f));
            float yaw = Drift > 0f ? Mathf.Sin(Time.unscaledTime * 0.12f) * 25f * Drift : 0f;
            Quaternion rotation = Quaternion.Euler(Pitch, yaw, 0f);
            Vector3 position = focus + rotation * new Vector3(0f, 0f, -distance);

            trauma = Mathf.Max(trauma - Time.unscaledDeltaTime * 1.8f, 0f);
            kick = Mathf.Max(kick - Time.unscaledDeltaTime * 6f, 0f);
            float strength = trauma * trauma;
            float t = Time.unscaledTime * 28f;
            var shake = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (0.9f * strength);
            float roll = (Mathf.PerlinNoise(t * 0.7f, 5.1f) - 0.5f) * 3f * strength;
            transform.SetPositionAndRotation(position + rotation * shake - kickDirection * (kick * 0.12f),
                rotation * Quaternion.Euler(0f, 0f, roll));
        }

        void Frame()
        {
            aspect = view.aspect;
            float halfVertical = view.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float halfHorizontal = Mathf.Atan(Mathf.Tan(halfVertical) * aspect);
            float depth = HalfDepth * Mathf.Sin(Pitch * Mathf.Deg2Rad);
            distance = Mathf.Max(HalfWidth / Mathf.Tan(halfHorizontal), depth / Mathf.Tan(halfVertical));
        }
    }
}
