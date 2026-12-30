using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.CraterArena
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float groundedStick = -2f;

        private CharacterController controller;
        private float verticalVelocity;

        public Vector3 InputDirection { get; private set; }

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
            Vector2 input = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
            }

            input = Vector2.ClampMagnitude(input, 1f);
            InputDirection = new Vector3(input.x, 0f, input.y);

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = groundedStick;
            else
                verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = new Vector3(input.x, 0f, input.y) * moveSpeed;
            motion.y = verticalVelocity;
            controller.Move(motion * Time.deltaTime);
        }
    }
}
