using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RogueLike25D.GAS
{
    // Camera-space UI keeps glyphs at a readable size regardless of world/camera scale.
    [DefaultExecutionOrder(1100)]
    public sealed class CombatTextPresenter : MonoBehaviour
    {
        private sealed class Popup
        {
            public RectTransform rect;
            public Text label;
            public Vector3 point;
            public Color color;
            public float age, lifetime, horizontal;
            public bool critical;public int groupCast;public AbilitySystemComponent groupVictim;public float damageTotal;
        }

        private const int MaximumVisible = 96;
        private readonly List<Popup> visible = new List<Popup>();
        private readonly Stack<Popup> available = new Stack<Popup>();
        private Canvas canvas;
        private RectTransform canvasRect;
        private Font font;
        private int sequence;
        public int TotalSpawned { get; private set; }
        public int CriticalSpawned { get; private set; }
        public int ActiveCount => visible.Count;
        public Text LastLabel { get; private set; }

        public static Text Spawn(Vector3 point, string value, Color color, bool critical = false)
        {
            var presenter = FindAnyObjectByType<CombatTextPresenter>();
            if (!presenter)
                presenter = new GameObject("Combat text UI").AddComponent<CombatTextPresenter>();
            return presenter.Emit(point, value, color, critical);
        }

        public static Text GroupedDamage(AbilitySystemComponent victim,int cast,Vector3 point,float amount,Color color,bool critical)
        {
            var presenter=FindAnyObjectByType<CombatTextPresenter>();if(!presenter)presenter=new GameObject("Combat text UI").AddComponent<CombatTextPresenter>();
            Popup group=null;foreach(var popup in presenter.visible)if(popup.groupCast==cast&&popup.groupVictim==victim&&popup.age<.35f){group=popup;break;}
            if(group==null){presenter.Emit(point,"",color,critical);group=presenter.visible[presenter.visible.Count-1];group.groupCast=cast;group.groupVictim=victim;}
            group.damageTotal+=amount;group.critical|=critical;group.label.text="-"+Mathf.RoundToInt(group.damageTotal).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+(group.critical?"!":"");return group.label;
        }

        private void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 0.8f;
            canvas.sortingLayerName = "HUD";
            canvas.sortingOrder = 90;
            canvasRect = GetComponent<RectTransform>();
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.matchWidthOrHeight = 0.5f;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Microsoft YaHei UI" }, 48);
            // No GraphicRaycaster: floating numbers cannot steal attack or upgrade input.
        }

        private Popup CreatePopup()
        {
            var item = new GameObject("Damage number", typeof(RectTransform), typeof(InkText), typeof(Outline));
            item.transform.SetParent(transform, false);
            var rect = item.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(280, 90);
            var label = item.GetComponent<Text>();
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = false;
            var outline = item.GetComponent<Outline>();
            outline.effectColor = new Color(0.025f, 0.02f, 0.015f, 1);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            return new Popup { rect = rect, label = label };
        }

        private Text Emit(Vector3 point, string value, Color color, bool critical)
        {
            if (visible.Count >= MaximumVisible) Recycle(0);
            var popup = available.Count > 0 ? available.Pop() : CreatePopup();
            popup.groupCast=0;popup.groupVictim=null;popup.damageTotal=0;
            popup.point = point;
            popup.color = color;
            popup.age = 0;
            popup.lifetime = critical ? 1.05f : 0.8f;
            popup.horizontal = (sequence++ % 5 - 2) * 18;
            popup.critical = critical;
            popup.label.text = value;
            popup.label.fontSize = critical ? 50 : 30;
            popup.label.color = color;
            popup.rect.gameObject.SetActive(true);
            popup.rect.SetAsLastSibling();
            visible.Add(popup);
            TotalSpawned++;
            if (critical) CriticalSpawned++;
            LastLabel = popup.label;
            Position(popup);
            return popup.label;
        }

        private void Position(Popup popup)
        {
            var camera = canvas.worldCamera;
            if (!camera) return;
            var viewport = camera.WorldToViewportPoint(popup.point);
            popup.rect.gameObject.SetActive(viewport.z > 0);
            float t = popup.age / popup.lifetime;
            float drift = popup.horizontal * Mathf.Min(1, popup.age * 2);
            popup.rect.anchoredPosition = new Vector2(
                (viewport.x - 0.5f) * canvasRect.rect.width + popup.horizontal + drift,
                (viewport.y - 0.5f) * canvasRect.rect.height + t * (popup.critical ? 78 : 56));
            float scale = popup.critical ? 1 + 0.65f * Mathf.Pow(Mathf.Max(0, 1 - popup.age / 0.18f), 2) : 1;
            popup.rect.localScale = Vector3.one * scale;
            popup.rect.localRotation = Quaternion.Euler(0, 0, popup.critical ? -7 * Mathf.Max(0, 1 - popup.age / 0.2f) : 0);
            var color = popup.color;
            color.a *= 1 - Mathf.InverseLerp(0.65f, 1, t);
            popup.label.color = color;
        }

        private void LateUpdate()
        {
            if (!canvas.worldCamera) canvas.worldCamera = Camera.main;
            for (int i = visible.Count - 1; i >= 0; i--)
            {
                var popup = visible[i];
                popup.age += Time.deltaTime;
                if (popup.age >= popup.lifetime) Recycle(i);
                else Position(popup);
            }
        }

        private void Recycle(int index)
        {
            var popup = visible[index];
            visible.RemoveAt(index);
            popup.rect.gameObject.SetActive(false);
            available.Push(popup);
        }

        private void OnDestroy() { if (font) Destroy(font); }
    }
}
