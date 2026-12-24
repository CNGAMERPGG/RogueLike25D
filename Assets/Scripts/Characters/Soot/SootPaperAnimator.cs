using UnityEngine;
using UnityEngine.Rendering;

namespace RogueLike25D
{
    public sealed class SootPaperAnimator : MonoBehaviour
    {
        public const string LibraryResource = "Characters/Soot/SootLibrary";
        public const string CleanLibraryResource = "Characters/Soot/Clean/SootLibrary";
        public SootAnimationLibrary library;
        public bool animateAutomatically = true;
        [Range(0.2f, 2f)] public float walkPeriod = 0.8f;
        [Range(1f, 5f)] public float idlePeriod = 2.4f;
        public int FacingIndex { get; private set; }
        public bool Mirrored { get; private set; }
        public bool IsMoving => movement.sqrMagnitude > 0.001f;
        public bool IsRunning => running;
        public float AnimationTime => elapsed;
        public bool CombatFacingLocked {get;set;}
        public Transform Rig => mirrorRoot;
        public Transform Bone(int index) => bones[index];
        public Vector3 PalmLocal(int index)
        {
            var direction=library.directions[FacingIndex];
            Vector2 point=index==3?direction.leftPalm:direction.rightPalm;
            return point.sqrMagnitude>0.001f?(Vector3)point:new Vector3(0,-0.55f,0);
        }
        public void SetPartLayer(int index,int order)
        {
            renderers[index].sortingOrder=order;
            var position=bones[index].localPosition;position.z=-order*0.002f;bones[index].localPosition=position;
        }

        private Transform mirrorRoot;
        private Transform[] bones;
        private SpriteRenderer[] renderers;
        private Vector2 movement;
        private bool running;
        private float elapsed;
        private int displayedDirection = -1;
        private static readonly string[] PartNames = {
            "Head", "Torso", "Tail", "LeftArm", "RightArm", "ScarfCollar",
            "LeftLeg", "RightLeg", "ScarfEnds"
        };

        public static SootPaperAnimator Attach(Transform paperVisual)
        {
            var data = Resources.Load<SootAnimationLibrary>(CleanLibraryResource);
            if (!data) data = Resources.Load<SootAnimationLibrary>(LibraryResource);
            if (!paperVisual || !data || !data.IsReady) return null;
            var animator = paperVisual.GetComponent<SootPaperAnimator>();
            if (!animator) animator = paperVisual.gameObject.AddComponent<SootPaperAnimator>();
            animator.Configure(data);
            var oldRenderer = paperVisual.GetComponent<SpriteRenderer>();
            if (oldRenderer) oldRenderer.enabled = false;
            return animator;
        }

        private void Awake()
        {
            if (library && library.IsReady) Configure(library);
        }

        public void Configure(SootAnimationLibrary data)
        {
            library = data;
            if (!library || !library.IsReady) return;
            mirrorRoot = transform.Find("Soot Cutout Rig");
            if (!mirrorRoot)
            {
                mirrorRoot = new GameObject("Soot Cutout Rig").transform;
                mirrorRoot.SetParent(transform, false);
            }
            bones = new Transform[9];
            renderers = new SpriteRenderer[9];
            for (int i = 0; i < 9; i++)
            {
                bones[i] = mirrorRoot.Find(PartNames[i]);
                if (!bones[i])
                {
                    bones[i] = new GameObject(PartNames[i], typeof(SpriteRenderer)).transform;
                    bones[i].SetParent(mirrorRoot, false);
                }
                renderers[i] = bones[i].GetComponent<SpriteRenderer>();
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
            displayedDirection = -1;
            SetDirection(FacingIndex, Mirrored);
            SamplePose(0f, false);
        }

        public static void ResolveFacing(Vector2 input, out int facing, out bool mirror)
        {
            float x = Mathf.Abs(input.x), y = Mathf.Abs(input.y);
            mirror = input.x < 0f;
            if (x <= y * 0.41421356f) facing = input.y > 0f ? 4 : 0;
            else if (y <= x * 0.41421356f) facing = 2;
            else facing = input.y > 0f ? 3 : 1;
            if (facing == 0 || facing == 4) mirror = false;
        }

        public void SetMotion(Vector2 input, bool sprint)
        {
            movement = Vector2.ClampMagnitude(input, 1f);
            running = sprint;
            if (IsMoving && !CombatFacingLocked)
            {
                ResolveFacing(input, out int facing, out bool mirror);
                SetDirection(facing, mirror);
            }
        }

        public void SetDirection(int facing, bool mirror)
        {
            FacingIndex = Mathf.Clamp(facing, 0, 4);
            Mirrored = mirror;
            if (!library || bones == null) return;
            mirrorRoot.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
            if (displayedDirection == FacingIndex) return;
            var data = library.directions[FacingIndex];
            for (int i = 0; i < 9; i++)
            {
                renderers[i].sprite = data.parts[i];
                renderers[i].sharedMaterial = data.material;
            }
            displayedDirection = FacingIndex;
        }

        private void Update()
        {
            if (!animateAutomatically || bones == null) return;
            elapsed += Time.deltaTime;
            SamplePose(elapsed, IsMoving, running);
        }

        public void SamplePose(float time, bool walking, bool sprint = false)
        {
            if (bones == null) return;
            float period = walking ? walkPeriod / (sprint ? 1.5f : 1f) : idlePeriod;
            float phase = time * Mathf.PI * 2f / Mathf.Max(0.01f, period);
            float step = Mathf.Sin(phase);
            float breath = Mathf.Sin(time * Mathf.PI * 2f / idlePeriod);
            float bob = walking ? (1f - Mathf.Cos(phase * 2f)) * 0.013f : breath * 0.008f;
            float side = FacingIndex == 2 ? 1f : (FacingIndex == 1 || FacingIndex == 3 ? 0.6f : 0.15f);
            float limbSwing = walking ? step * (sprint ? 31f : 25f) * side : 0f;
            float armSwing = walking ? step * 19f * side : breath * 1.2f;
            float spread = Mathf.Lerp(0.105f, 0.055f, side);
            float shoulders = Mathf.Lerp(0.205f, 0.09f, side);
            float headX = FacingIndex == 2 ? 0.10f : (FacingIndex == 1 || FacingIndex == 3 ? 0.035f : 0f);
            SetBone(0, new Vector2(headX, 1.345f + bob), walking ? -step * 1.2f : breath * 1.3f, 9);
            SetBone(1, new Vector2(0f, 0.625f + bob), walking ? -step * 1.5f * side : 0f, 4);
            bones[1].localScale = new Vector3(1f + breath * 0.007f, 1f + breath * 0.01f, 1f);
            SetBone(2, new Vector2(0.10f, 0.70f + bob), Mathf.Sin(phase + 0.6f) * (walking ? 11f : 6f), 0);
            SetBone(3, new Vector2(-shoulders, 1.275f + bob), armSwing, 2);
            SetBone(4, new Vector2(shoulders, 1.275f + bob), -armSwing, FacingIndex >= 3 ? 3 : 6);
            SetBone(5, new Vector2(headX * 0.25f, 1.325f + bob), 0f, 8);
            SetBone(6, new Vector2(-spread, 0.735f + (walking ? Mathf.Max(0f, step) * 0.065f : 0f)), -limbSwing, 1);
            SetBone(7, new Vector2(spread, 0.735f + (walking ? Mathf.Max(0f, -step) * 0.065f : 0f)), limbSwing, 3);
            bones[6].localScale = new Vector3(1f, 1f - (walking ? step * 0.035f * (1f - side) : 0f), 1f);
            bones[7].localScale = new Vector3(1f, 1f + (walking ? step * 0.035f * (1f - side) : 0f), 1f);
            SetBone(8, new Vector2(-0.05f, 1.34f + bob), Mathf.Sin(phase + 1f) * (walking ? 10f : 4f), FacingIndex >= 3 ? 7 : 2);
        }

        private void SetBone(int index, Vector2 position, float angle, int order)
        {
            bones[index].localPosition = new Vector3(position.x, position.y, -order * 0.002f);
            bones[index].localRotation = Quaternion.Euler(0f, 0f, angle);
            bones[index].localScale = Vector3.one;
            renderers[index].sortingOrder = order;
        }
    }
}
