using UnityEngine;

namespace RogueLike25D.GAS
{
    // Restore the previous additive offset before the movement script follows the player.
    [DefaultExecutionOrder(1000)]
    public sealed class CombatCameraShake : MonoBehaviour
    {
        [Range(0, 1)] public float intensity = 1;
        private float remaining, duration, age;
        private Vector3 offset;
        public float Remaining => remaining;
        public Vector3 AppliedOffset => offset;
        public int CriticalImpacts { get; private set; }

        public static void CriticalHit()
        {
            var camera = Camera.main;
            if (!camera) return;
            var shake = camera.GetComponent<CombatCameraShake>();
            if (!shake) shake = camera.gameObject.AddComponent<CombatCameraShake>();
            shake.Impulse();
        }

        public void Impulse()
        {
            CriticalImpacts++;
            duration = 0.2f;
            remaining = duration; // Many critical victims refresh one bounded impulse.
            age = 0;
        }

        private void RemoveOffset()
        {
            transform.position -= offset;
            offset = Vector3.zero;
        }

        private void Update() { RemoveOffset(); }

        private void LateUpdate()
        {
            if (remaining <= 0 || Time.deltaTime <= 0 || PlayerProgression.ChoiceOpen) return;
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            age += Time.deltaTime;
            if (remaining <= 0) return;
            float envelope = remaining / duration;
            float amplitude = 0.16f * intensity * envelope * envelope;
            offset = (transform.right * Mathf.Sin(age * 127 + 0.6f)
                + transform.up * Mathf.Sin(age * 173 + 1.9f) * 0.7f) * amplitude;
            transform.position += offset;
        }

        private void OnDisable() { RemoveOffset(); remaining = 0; }
    }
}
