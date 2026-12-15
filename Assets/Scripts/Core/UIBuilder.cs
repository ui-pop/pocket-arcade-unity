using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade.Core
{
    /// <summary>
    /// Helper utilities for constructing crisp uGUI layouts at runtime without external prefab dependencies.
    /// </summary>
    public static class UIBuilder
    {
        private static Font _cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont != null) return _cachedFont;

                // Prioritize OS fonts with Japanese glyph coverage, falling back to Unity built-in fonts.
                try
                {
                    _cachedFont = Font.CreateDynamicFontFromOSFont(
                        new[]
                        {
                            "Hiragino Sans",
                            "Hiragino Kaku Gothic ProN",
                            "Yu Gothic",
                            "Meiryo",
                            "Noto Sans CJK JP",
                            "Noto Sans JP",
                            "Arial"
                        },
                        24
                    );
                }
                catch
                {
                    _cachedFont = null;
                }

                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _cachedFont;
            }
        }

        public static Canvas CreateRootCanvas(string name, int sortOrder = 0)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform StretchFill(RectTransform rt, float padLeft = 0f, float padBottom = 0f, float padRight = 0f, float padTop = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padLeft, padBottom);
            rt.offsetMax = new Vector2(-padRight, -padTop);
            return rt;
        }

        public static Image CreatePanel(string name, Transform parent, Color color, bool rounded = false)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = MaterialHelper.GetRoundedRectSprite();
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = CreateRect(name, parent);
            Text txt = rt.gameObject.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            UnityAction onClick,
            bool rounded = true)
        {
            Image bg = CreatePanel(name, parent, bgColor, rounded);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;

            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = CreateText("Label", bg.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                StretchFill(txt.rectTransform, 8f, 4f, 8f, 4f);
            }

            return btn;
        }

        public static void AddPointerListener(GameObject target, EventTriggerType eventType, Action<PointerEventData> callback)
        {
            EventTrigger trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();

            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
            entry.callback.AddListener(data => callback?.Invoke((PointerEventData)data));
            trigger.triggers.Add(entry);
        }
    }
}
