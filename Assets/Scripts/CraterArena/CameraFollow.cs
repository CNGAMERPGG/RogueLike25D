using UnityEngine;

namespace RogueLike25D.CraterArena
{
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 15f, -13f);
        [SerializeField] private float pitch = 52f;
        [SerializeField] private float orthographicSize = 13.5f;
        [SerializeField] private float followSharpness = 7f;
        [SerializeField] private Vector2 arenaHalfExtents = new Vector2(11.2f, 11.2f);

        private Camera cameraComponent;

        public Transform Target { get => target; set => target = value; }
        public Vector3 Offset { get => offset; set => offset = value; }
        public float Pitch { get => pitch; set => pitch = value; }
        public float OrthographicSize { get => orthographicSize; set => orthographicSize = Mathf.Max(0.1f, value); }
        public Vector2 ArenaHalfExtents { get => arenaHalfExtents; set => arenaHalfExtents = value; }

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            if (!cameraComponent) return;
            cameraComponent.orthographic = true;
            cameraComponent.orthographicSize = orthographicSize;
            cameraComponent.nearClipPlane = 0.1f;
            cameraComponent.farClipPlane = 100f;
        }

        private void LateUpdate()
        {
            if (!target) return;

            Vector3 desiredTarget = target.position;
            desiredTarget.x = Mathf.Clamp(desiredTarget.x, -arenaHalfExtents.x, arenaHalfExtents.x);
            desiredTarget.z = Mathf.Clamp(desiredTarget.z, -arenaHalfExtents.y, arenaHalfExtents.y);
            Vector3 desiredPosition = desiredTarget + offset;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
