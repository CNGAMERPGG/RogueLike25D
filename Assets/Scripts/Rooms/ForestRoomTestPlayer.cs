using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.Rooms
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ForestRoomTestPlayer : MonoBehaviour
    {
        public float moveSpeed = 5f;
        public int Health { get; private set; } = 20;
        public int MaxHealth => 20;

        private CharacterController controller;
        private float attackCooldown;
        private Renderer bodyRenderer;
        private Color originalColor = Color.white;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            bodyRenderer = GetComponent<Renderer>();
            if (bodyRenderer) { bodyRenderer.sharedMaterial = ForestRoomTestMaterials.PlayerMaterial; originalColor = bodyRenderer.sharedMaterial.color; }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            Vector2 input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                if (keyboard.spaceKey.wasPressedThisFrame) Attack();
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Attack();
            input = Vector2.ClampMagnitude(input, 1f);
            controller.Move(new Vector3(input.x, -2f, input.y) * moveSpeed * Time.deltaTime);
            transform.position = new Vector3(transform.position.x, 0.55f, transform.position.z);
            attackCooldown -= Time.deltaTime;
        }

        private void Attack()
        {
            if (attackCooldown > 0f) return;
            ForestRoomTestEnemy.DamageNearby(transform.position, 2.6f, 2f);
            attackCooldown = 0.35f;
        }

        public void ReceiveDamage(int damage)
        {
            Health = Mathf.Max(0, Health - Mathf.Max(0, damage));
            if (bodyRenderer) bodyRenderer.material.color = Color.Lerp(originalColor, Color.red, 0.55f);
            CancelInvoke(nameof(RestoreColor));
            Invoke(nameof(RestoreColor), 0.12f);
            if (Health == 0) ResetHealth();
        }

        private void RestoreColor()
        {
            if (bodyRenderer) bodyRenderer.material.color = originalColor;
        }

        private void ResetHealth() { Health = MaxHealth; }
    }
}
