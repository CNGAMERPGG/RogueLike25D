using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController25D : MonoBehaviour
    {
        public Camera followCamera;
        public Transform paperVisual;
        public float moveSpeed = 4f;
        public Vector3 InputDirection{get;private set;}
        public Vector3 LocomotionDelta{get;private set;}
        [Header("Camera framing"), Range(2.5f, 12f)]
        public float cameraSize = 6.4f;
        public float cameraHeight=14f,cameraPitch=55f;
        private CharacterController controller;
        private Vector3 cameraOffset;private Vector3 arenaFocus;public bool ArenaCameraLocked{get;private set;}
        private bool easingArena;private float easeAge,easeDuration,easeSize;private Vector3 easePosition;private Quaternion easeRotation;
        public bool ArenaCameraTransitioning=>easingArena;
        public void EaseArenaCamera(Vector3 center,float size,float height,float pitch,float seconds)
        {
            if(!followCamera)followCamera=Camera.main;if(!followCamera)return;
            easePosition=followCamera.transform.position;easeRotation=followCamera.transform.rotation;easeSize=followCamera.orthographicSize;
            arenaFocus=center;cameraSize=size;cameraHeight=height;cameraPitch=pitch;cameraOffset=new Vector3(0,height,-height/Mathf.Tan(pitch*Mathf.Deg2Rad));
            ArenaCameraLocked=true;easingArena=true;easeAge=0;easeDuration=Mathf.Max(.01f,seconds);
        }
        private SootPaperAnimator sootAnimator;
        private GAS.AbilitySystemComponent abilitySystem;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!followCamera) followCamera = Camera.main;
            if (followCamera)
            {
                followCamera.orthographicSize = cameraSize;
                followCamera.allowMSAA = true;
                followCamera.allowDynamicResolution = false;
                SetCameraFraming(cameraSize,cameraHeight,cameraPitch);
            }
            if (paperVisual)
            {
                sootAnimator = SootPaperAnimator.Attach(paperVisual);
                if (sootAnimator)
                {
                    controller.height = 1.9f;
                    controller.center = new Vector3(0f, 0.95f, 0f);
                }
            }
        }

        public void SetCameraFraming(float size,float height,float pitch)
        {
            easingArena=false;ArenaCameraLocked=false;cameraSize=size;cameraHeight=height;cameraPitch=pitch;
            if(!followCamera)followCamera=Camera.main;if(!followCamera)return;
            cameraOffset=new Vector3(0,height,-height/Mathf.Tan(pitch*Mathf.Deg2Rad));
            followCamera.orthographicSize=size;followCamera.transform.SetPositionAndRotation(transform.position+cameraOffset,Quaternion.Euler(pitch,0,0));
        }
        private void Update()
        {
            LocomotionDelta=Vector3.zero;
            if(GAS.CharacterSelection.IsOpen||GAS.VictoryScreen.IsOpen||GAS.PlayerProgression.ChoiceOpen){if(sootAnimator)sootAnimator.SetMotion(Vector2.zero,false);return;}
            var keyboard = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool sprint = false;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                        - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                        - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }
            input = Vector2.ClampMagnitude(input, 1f);
            if (!abilitySystem) abilitySystem = GetComponent<GAS.AbilitySystemComponent>();
            float effectiveSpeed = moveSpeed;
            if (abilitySystem && abilitySystem.Model != null)
            {
                var model = abilitySystem.Model;
                effectiveSpeed = model.Attributes.Get("MoveSpeed");
                if (model.Tags.Has("State.Dead") || model.Tags.Has("State.Stunned") || model.Tags.Has("State.Rooted") || model.Tags.Has("State.Dashing"))
                { input = Vector2.zero; sprint = false; }
                if (input.sqrMagnitude > 0.01f) abilitySystem.LastMoveDirection = new Vector3(input.x,0,input.y).normalized;
            }
            if (sootAnimator) sootAnimator.SetMotion(input, sprint);
            var velocity = new Vector3(input.x, 0f, input.y) * effectiveSpeed * (sprint ? 1.6f : 1f);
            InputDirection=new Vector3(input.x,0,input.y);
            velocity.y = -2f;
            var before=transform.position;controller.Move(velocity * Time.deltaTime);LocomotionDelta=transform.position-before;LocomotionDelta=new Vector3(LocomotionDelta.x,0,LocomotionDelta.z);
        }

        public void LockArenaCamera(Vector3 center,float size,float height,float pitch){SetCameraFraming(size,height,pitch);arenaFocus=center;ArenaCameraLocked=true;if(followCamera)followCamera.transform.position=arenaFocus+cameraOffset;}
        private void LateUpdate(){RefreshFollowCamera();}
        public void RefreshFollowCamera()
        {
            if (!followCamera) return;
            if(easingArena)
            {
                if(Time.timeScale>0&&!GAS.PlayerProgression.ChoiceOpen)easeAge+=Time.deltaTime;
                float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(easeAge/easeDuration));
                followCamera.transform.SetPositionAndRotation(Vector3.Lerp(easePosition,arenaFocus+cameraOffset,t),Quaternion.Slerp(easeRotation,Quaternion.Euler(cameraPitch,0,0),t));
                followCamera.orthographicSize=Mathf.Lerp(easeSize,cameraSize,t);if(easeAge>=easeDuration)easingArena=false;
                if(paperVisual)paperVisual.rotation=followCamera.transform.rotation;return;
            }
            followCamera.transform.position = ArenaCameraLocked?arenaFocus+cameraOffset:Vector3.Lerp(followCamera.transform.position,
                transform.position + cameraOffset, 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (paperVisual) paperVisual.rotation = followCamera.transform.rotation;
        }

        private void OnGUI()
        {
            if (abilitySystem && abilitySystem.Model != null) return;
            GUI.Box(new Rect(16, 16, 360, 65), "Soot  |  8 directions / cutout animation");
            GUI.Label(new Rect(28, 47, 340, 24), "WASD / Arrow keys: Move     Shift: Run");
        }
    }
}
