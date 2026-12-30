using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.CraterArena
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CraterPlayerMovement : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float groundedStick = -2f;

        private CharacterController controller;
        private float verticalVelocity;

        public Vector3 InputDirection { get; private set; }
        public float MoveSpeed => moveSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.25f;
            controller.slopeLimit = 45f;
        }

        private void Update()
        {
            float horizontal = 0f;
            float vertical = 0f;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
            }

            Vector2 planar = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
            InputDirection = new Vector3(planar.x, 0f, planar.y);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = groundedStick;
            else
                verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = new Vector3(planar.x, 0f, planar.y) * moveSpeed;
            motion.y = verticalVelocity;
            controller.Move(motion * Time.deltaTime);
        }
    }
}
