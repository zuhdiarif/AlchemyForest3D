using System;
using AlchemyForest.Core;
using AlchemyForest.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlchemyForest.UI
{
    public enum AlchemyFontStyle
    {
        Body = 0,
        BodyBold = 1,
        Display = 2
    }

    public sealed class UiButtonHoverSfx : MonoBehaviour, IPointerEnterHandler
    {
        private const float CooldownSeconds = 0.06f;
        private static float _lastHoverSfxTime = -10.0f;

        private UnityEngine.UI.Button _button;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button == null)
            {
                _button = GetComponent<UnityEngine.UI.Button>();
            }
            if (_button != null && !_button.interactable)
            {
                return;
            }
            float now = Time.unscaledTime;
            if (now >= _lastHoverSfxTime && now - _lastHoverSfxTime < CooldownSeconds)
            {
                return;
            }
            _lastHoverSfxTime = now;
            AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiHover, 0.05f, 0.42f);
        }
    }

    public static class UiFactory
    {
        private static TMP_FontAsset _displayFont;
        private static TMP_FontAsset _bodyFont;
        private static TMP_FontAsset _bodyBoldFont;

        public static TMP_FontAsset DisplayFont
        {
            get
            {
                if (_displayFont == null) _displayFont = LoadFont("UI/Fonts/AlchemyDisplaySDF");
                return _displayFont;
            }
        }

        public static TMP_FontAsset BodyFont
        {
            get
            {
                if (_bodyFont == null) _bodyFont = LoadFont("UI/Fonts/AlchemyBodySDF");
                return _bodyFont;
            }
        }

        public static TMP_FontAsset BodyBoldFont
        {
            get
            {
                if (_bodyBoldFont == null) _bodyBoldFont = LoadFont("UI/Fonts/AlchemyBodyBoldSDF");
                return _bodyBoldFont;
            }
        }

        private static TMP_FontAsset LoadFont(string resourcePath)
        {
            TMP_FontAsset f = Resources.Load<TMP_FontAsset>(resourcePath);
            if (f == null) f = TMP_Settings.defaultFontAsset;
            return f;
        }

        public static Canvas EnsureMainCanvas(Transform parent)
        {
            Transform existingTf = parent != null ? parent.Find("AlchemyCanvas") : null;
            Canvas existing = existingTf != null ? existingTf.GetComponent<Canvas>() : null;
            if (existing != null)
            {
                if (!existing.gameObject.activeSelf)
                {
                    existing.gameObject.SetActive(true);
                }
                return existing;
            }
            GameObject go = new GameObject("AlchemyCanvas");
            go.layer = 5;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.pixelPerfect = true;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject CreatePanel(string name, Transform parent, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool withShadow = true, Sprite customSprite = null, bool useSliced = true, bool raycastTarget = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = customSprite != null ? customSprite : UiSprites.ParchmentFrame;
            bool sliced = useSliced && img.sprite != null && img.sprite.border != Vector4.zero;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            if (sliced) img.pixelsPerUnitMultiplier = 2.0f;
            img.color = bgColor;
            img.raycastTarget = raycastTarget;

            if (withShadow)
            {
                Shadow sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0.06f, 0.04f, 0.02f, 0.36f);
                sh.effectDistance = new Vector2(2.0f, -3.0f);
            }
            return go;
        }

        public static void SetRaycastTarget(GameObject go, bool raycastTarget, bool includeChildren = false)
        {
            if (go == null) return;
            if (includeChildren)
            {
                Graphic[] graphics = go.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < graphics.Length; i++)
                {
                    graphics[i].raycastTarget = raycastTarget;
                }
            }
            else
            {
                Graphic g = go.GetComponent<Graphic>();
                if (g != null) g.raycastTarget = raycastTarget;
            }
        }

        public static Canvas AddSubCanvas(GameObject go, bool overrideSorting = false)
        {
            if (go == null) return null;
            Canvas sub = go.GetComponent<Canvas>();
            if (sub == null) sub = go.AddComponent<Canvas>();
            sub.overrideSorting = overrideSorting;
            sub.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            return sub;
        }

        public static GameObject CreateCedarFramedPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, bool popIn = true)
        {
            GameObject outer = CreatePanel(name, parent, AlchemyPalette.CedarFrame, anchorMin, anchorMax, Vector2.zero, Vector2.zero, true, UiSprites.CedarFrame, true);
            CreatePanel("InnerParchment", outer.transform, AlchemyPalette.Parchment, Vector2.zero, Vector2.one, new Vector2(7.0f, 7.0f), new Vector2(-7.0f, -7.0f), false, UiSprites.ParchmentFrame, true);
            if (popIn)
            {
                outer.AddComponent<UiPanelPopIn>();
            }
            return outer;
        }

        public static GameObject CreateRibbonHeader(string name, Transform parent, string title, Color ribbonColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, int fontSize = 18)
        {
            GameObject ribbon = CreatePanel(name, parent, ribbonColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero, true, UiSprites.RibbonBanner, true);
            TextMeshProUGUI lbl = CreateTmpText("HeaderText", ribbon.transform, title, fontSize, textColor, TextAlignmentOptions.Center, AlchemyFontStyle.Display);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(18.0f, 2.0f);
            lRt.offsetMax = new Vector2(-18.0f, -2.0f);
            return ribbon;
        }

        public static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft,
            AlchemyFontStyle style = AlchemyFontStyle.Body,
            bool enableWrap = true
        )
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = style == AlchemyFontStyle.Display
                ? DisplayFont
                : (style == AlchemyFontStyle.BodyBold ? BodyBoldFont : BodyFont);
            tmp.text = text ?? "";
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = enableWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.enableAutoSizing = false;
            tmp.extraPadding = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static GameObject CreateStatusPill(string name, Transform parent, string text, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax, float fontSize = 17.5f)
        {
            GameObject pill = CreatePanel(name, parent, bgColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true, false);
            TextMeshProUGUI lbl = CreateTmpText("PillTxt", pill.transform, text, fontSize, textColor, TextAlignmentOptions.Center, AlchemyFontStyle.BodyBold, false);
            RectTransform lRt = lbl.GetComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(6.0f, 1.0f);
            lRt.offsetMax = new Vector2(-6.0f, -1.0f);
            return pill;
        }

        public static UnityEngine.UI.Image CreateIcon(string name, Transform parent, Sprite sprite, Color tint, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool preserveAspect = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite != null ? sprite : UiSprites.ProgressFill;
            img.color = tint;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            return img;
        }

        public static GameObject CreateLayeredPotionFlask(string name, Transform parent, Color liquidColor, bool withGlow = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.AddComponent<RectTransform>();

            if (withGlow)
            {
                UnityEngine.UI.Image glow = CreateIcon("Glow", root.transform, UiSprites.GlowHalo, new Color(liquidColor.r, liquidColor.g, liquidColor.b, 0.55f), Vector2.zero, Vector2.one, new Vector2(-6.0f, -6.0f), new Vector2(6.0f, 6.0f));
                glow.gameObject.AddComponent<UiSlowSpin>().DegreesPerSecond = 18.0f;
            }

            CreateIcon("Liquid", root.transform, UiSprites.FlaskLiquid, liquidColor, Vector2.zero, Vector2.one, new Vector2(2.0f, 2.0f), new Vector2(-2.0f, -2.0f));
            CreateIcon("Glass", root.transform, UiSprites.FlaskGlass, Color.white, Vector2.zero, Vector2.one, new Vector2(2.0f, 2.0f), new Vector2(-2.0f, -2.0f));
            return root;
        }

        public static UnityEngine.UI.Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor, Action onClick, float height = 40.0f, float fontSize = 14.0f, Sprite leadingIcon = null, Color? iconTint = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.0f, height);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = UiSprites.GlossButton;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.8f;
            img.color = bgColor;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.07f, 0.04f, 0.02f, 0.25f);
            sh.effectDistance = new Vector2(1.5f, -2.0f);

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.05f, 1.02f, 1.0f);
            cb.pressedColor = new Color(0.86f, 0.84f, 0.80f, 1.0f);
            btn.colors = cb;

            go.AddComponent<UiButtonHover>();
            go.AddComponent<UiButtonHoverSfx>();

            btn.onClick.AddListener(() =>
            {
                AlchemyAudioManager.Instance?.PlaySfx(AlchemySfxType.UiClick, 0.05f);
                onClick?.Invoke();
            });

            float leftPad = 10.0f;
            if (leadingIcon != null)
            {
                float iconSize = Mathf.Max(20.0f, height - 10.0f);
                UnityEngine.UI.Image ico = CreateIcon("Icon", go.transform, leadingIcon, iconTint ?? Color.white, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f), new Vector2(8.0f, -iconSize * 0.5f), new Vector2(8.0f + iconSize, iconSize * 0.5f));
                ico.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                leftPad = iconSize + 14.0f;
            }

            TextMeshProUGUI txt = CreateTmpText(
                "Label",
                go.transform,
                label,
                fontSize,
                textColor,
                leadingIcon != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center,
                AlchemyFontStyle.BodyBold
            );
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(leftPad, 3.0f);
            txtRt.offsetMax = new Vector2(-10.0f, -3.0f);

            return btn;
        }

        public static UnityEngine.UI.Image CreateProgressBar(string name, Transform parent, Color bgColor, Color fillColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject bg = CreatePanel(name, parent, bgColor, anchorMin, anchorMax, Vector2.zero, Vector2.zero, false, UiSprites.GlossButton, true, false);
            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bg.transform, false);
            RectTransform rt = fillGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3.0f, 3.0f);
            rt.offsetMax = new Vector2(-3.0f, -3.0f);

            UnityEngine.UI.Image fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = UiSprites.ProgressFill;
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1.0f;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        public static void CreateSparkleField(Transform parent, int count, Vector2 areaMin, Vector2 areaMax)
        {
            for (int i = 0; i < count; i++)
            {
                float nx = Mathf.Lerp(areaMin.x, areaMax.x, ((i * 0.6180339f) % 1.0f));
                float ny = Mathf.Lerp(areaMin.y, areaMax.y, ((i * 0.381966f + 0.17f) % 1.0f));
                float sz = 14.0f + (i % 3) * 6.0f;
                UnityEngine.UI.Image sp = CreateIcon(
                    "Sparkle_" + i,
                    parent,
                    UiSprites.SparkleStar,
                    new Color(1.0f, 0.92f, 0.58f, 0.85f),
                    new Vector2(nx, ny),
                    new Vector2(nx, ny),
                    new Vector2(-sz * 0.5f, -sz * 0.5f),
                    new Vector2(sz * 0.5f, sz * 0.5f)
                );
                UiSparkleDrift drift = sp.gameObject.AddComponent<UiSparkleDrift>();
                drift.PhaseOffset = i * 1.15f;
                drift.Speed = 1.8f + (i % 3) * 0.45f;
                drift.BobAmplitude = 4.0f + (i % 2) * 3.0f;
            }
        }

        public static void AttachHoldTrigger(GameObject go, Action onDown, Action onUp)
        {
            EventTrigger et = go.GetComponent<EventTrigger>();
            if (et == null) et = go.AddComponent<EventTrigger>();
            et.triggers.Clear();

            EventTrigger.Entry downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ => onDown?.Invoke());
            et.triggers.Add(downEntry);

            EventTrigger.Entry upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => onUp?.Invoke());
            et.triggers.Add(upEntry);
        }

        public static RectTransform CreateScrollColumn(string name, Transform parent, out Transform contentParent)
        {
            GameObject scrollGo = new GameObject(name);
            scrollGo.transform.SetParent(parent, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            UnityEngine.UI.Image bg = scrollGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = UiSprites.ParchmentFrame;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = AlchemyPalette.ParchmentDark;

            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28.0f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGo.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(6.0f, 6.0f);
            vpRt.offsetMax = new Vector2(-6.0f, -6.0f);
            viewport.AddComponent<UnityEngine.UI.Image>().color = new Color(1.0f, 1.0f, 1.0f, 0.02f);
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRt = content.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.0f, 1.0f);
            cRt.anchorMax = new Vector2(1.0f, 1.0f);
            cRt.pivot = new Vector2(0.5f, 1.0f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6.0f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = cRt;
            contentParent = content.transform;
            return scrollRt;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject go = parent.GetChild(i).gameObject;
                go.transform.SetParent(null);
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(go);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }
    }
}
