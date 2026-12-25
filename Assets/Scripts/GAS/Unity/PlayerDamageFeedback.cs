using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [DefaultExecutionOrder(1200)]
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class PlayerDamageFeedback : MonoBehaviour
    {
        public const float LowHealthThreshold = 0.35f;
        public const float FlashDuration = 0.42f;
        private static readonly int HitFlash = Shader.PropertyToID("_HitFlash");
        private readonly List<Renderer> paperParts = new List<Renderer>();
        private MaterialPropertyBlock properties;
        private AbilitySystemComponent actor;
        private float flashAge = FlashDuration, pulseAge;
        private GameObject screenRoot;
        private Canvas screenCanvas;
        private Image border;
        private Material borderMaterial;
        public float FlashIntensity { get; private set; }
        public float LowHealthSeverity { get; private set; }
        public int HitCount { get; private set; }
        public Image Border => border;

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
            actor = GetComponent<AbilitySystemComponent>();
            CachePaperParts();
            CreateBorder();
        }

        public void RefreshArt(){CachePaperParts();}
        private void CachePaperParts()
        {
            paperParts.Clear();
            foreach (var part in GetComponentsInChildren<Renderer>(true))
                if (part.sharedMaterial && part.sharedMaterial.HasProperty(HitFlash)) paperParts.Add(part);
        }

        private void CreateBorder()
        {
            var shader = Resources.Load<Shader>("Gameplay/LowHealthVignette");
            if (!shader) { Debug.LogError("Low health vignette shader missing.", this); return; }
            screenRoot = new GameObject("Low health screen border", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            screenCanvas = screenRoot.GetComponent<Canvas>();
            screenCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            screenCanvas.worldCamera = Camera.main;
            screenCanvas.planeDistance = 0.9f;
            screenCanvas.sortingLayerName = "HUD";
            screenCanvas.sortingOrder = 80;
            var scaler = screenRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.matchWidthOrHeight = 0.5f;
            var image = new GameObject("Black red vignette", typeof(RectTransform), typeof(Image));
            image.transform.SetParent(screenRoot.transform, false);
            var rect = image.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            border = image.GetComponent<Image>();
            border.raycastTarget = false;
            borderMaterial = new Material(shader) { name = "Player low-health border (runtime)" };
            border.material = borderMaterial;
            border.enabled = false;
        }

        public static void Hit(AbilitySystemComponent owner)
        {
            if (!owner || !owner.isPlayer) return;
            var feedback = owner.GetComponent<PlayerDamageFeedback>();
            if (!feedback) feedback = owner.gameObject.AddComponent<PlayerDamageFeedback>();
            feedback.HitCount++;
            feedback.flashAge = 0;
            if (feedback.paperParts.Count == 0) feedback.CachePaperParts();
            feedback.ApplyFlash(1);
        }

        private void ApplyFlash(float amount)
        {
            FlashIntensity = amount;
            if (properties == null) return;
            foreach (var part in paperParts)
            {
                if (!part) continue;
                part.GetPropertyBlock(properties);
                properties.SetFloat(HitFlash, amount);
                part.SetPropertyBlock(properties);
            }
        }

        private void LateUpdate()
        {
            if (!actor || actor.Model == null) return;
            float delta = Time.deltaTime;
            flashAge = Mathf.Min(FlashDuration, flashAge + delta);
            float flash = flashAge >= FlashDuration ? 0 :
                Mathf.Pow(0.5f + 0.5f * Mathf.Cos(flashAge * Mathf.PI * 2 / 0.16f), 2) * (1 - flashAge / FlashDuration);
            ApplyFlash(flash);

            float maximum = actor.Model.Attributes.Get("MaxHealth");
            float ratio = maximum <= 0 ? 1 : actor.Model.Attributes.Get("Health") / maximum;
            float desired = ratio >= LowHealthThreshold ? 0 :
                0.25f + 0.75f * Mathf.InverseLerp(LowHealthThreshold, 0.05f, ratio);
            LowHealthSeverity = Mathf.MoveTowards(LowHealthSeverity, desired, delta * 3);
            pulseAge += delta;
            if (screenCanvas && !screenCanvas.worldCamera) screenCanvas.worldCamera = Camera.main;
            if (border && borderMaterial)
            {
                border.enabled = LowHealthSeverity > 0.005f;
                borderMaterial.SetFloat("_Severity", LowHealthSeverity);
                borderMaterial.SetFloat("_Pulse", 0.5f + 0.5f * Mathf.Sin(pulseAge * Mathf.PI * 2 * 1.2f));
            }
        }

        private void OnDisable()
        {
            flashAge = FlashDuration;
            ApplyFlash(0);
            LowHealthSeverity = 0;
            if (border) border.enabled = false;
        }

        private void OnDestroy()
        {
            if (screenRoot) Destroy(screenRoot);
            if (borderMaterial) Destroy(borderMaterial);
        }
    }
}
