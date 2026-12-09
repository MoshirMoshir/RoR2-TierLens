using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TierLens
{
    // How the best choice of a picker menu is marked (adaptive mode).
    internal enum BestPickMarker { PulsingOutline, BestTag, DimOthers, Star, Off }

    // A picker option's place relative to the marked choice: not compared, the best pick, the item to scrap
    // (scrapper menu), or one of the rest.
    internal enum PickMark { None, Best, Scrap, Other }

    // A colored border around an item icon, the grade letter on a small plate in its bottom-right corner,
    // and the best-pick marker.
    internal sealed class GradeBadge : MonoBehaviour
    {
        private const string ObjectName = "TierLensBadge";
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color Red = new Color(1f, 0.3f, 0.25f, 1f);

        private Image dim;
        private GameObject outline;
        private Image glow, ring;
        private Image border;
        private Image plate;
        private Image star;
        private Image bestTag;
        private HGTextMeshProUGUI letter;
        private HGTextMeshProUGUI tagText;

        // Finds or creates the badge on an icon. The badge fills the icon's rect and ignores layout groups.
        public static GradeBadge On(RectTransform icon)
        {
            Transform existing = icon.Find(ObjectName);
            if (existing) return existing.GetComponent<GradeBadge>();

            GameObject go = new GameObject(ObjectName, typeof(RectTransform));
            go.transform.SetParent(icon, false);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch((RectTransform)go.transform, Vector2.zero, Vector2.one);

            GradeBadge badge = go.AddComponent<GradeBadge>();
            // Children are drawn in order: the dim layer goes under everything else.
            badge.dim = MakeImage(go.transform, "Dim", null);
            badge.dim.color = new Color(0f, 0f, 0f, 0.55f);
            Stretch(badge.dim.rectTransform, Vector2.zero, Vector2.one);

            badge.outline = new GameObject("BestOutline", typeof(RectTransform));
            badge.outline.transform.SetParent(go.transform, false);
            Stretch((RectTransform)badge.outline.transform, Vector2.zero, Vector2.one);
            Image glow = badge.glow = MakeImage(badge.outline.transform, "Glow", Sprites.Glow);
            glow.type = Image.Type.Sliced;
            glow.color = Gold;
            Stretch(glow.rectTransform, Vector2.zero, Vector2.one);
            glow.rectTransform.offsetMin = new Vector2(-10f, -10f);
            glow.rectTransform.offsetMax = new Vector2(10f, 10f);
            Image ring = badge.ring = MakeImage(badge.outline.transform, "Ring", Sprites.ThickFrame);
            ring.type = Image.Type.Sliced;
            ring.color = Gold;
            Stretch(ring.rectTransform, Vector2.zero, Vector2.one);
            badge.outline.AddComponent<Pulse>().Init(glow, ring);

            badge.border = MakeImage(go.transform, "Border", null);
            badge.border.type = Image.Type.Sliced;
            Stretch(badge.border.rectTransform, Vector2.zero, Vector2.one);

            badge.plate = MakeImage(go.transform, "Plate", Sprites.Plate);
            badge.plate.color = new Color(0.05f, 0.05f, 0.07f, 0.85f);

            badge.star = MakeImage(go.transform, "BestStar", Sprites.Star);
            badge.star.color = new Color(1f, 0.9f, 0.3f, 1f);
            Stretch(badge.star.rectTransform, new Vector2(-0.10f, 0.58f), new Vector2(0.42f, 1.10f));

            badge.bestTag = MakeImage(go.transform, "BestTag", Sprites.Plate);
            badge.bestTag.type = Image.Type.Sliced;
            badge.bestTag.color = Gold;
            Stretch(badge.bestTag.rectTransform, new Vector2(0.02f, 0.79f), new Vector2(0.62f, 0.99f));
            badge.tagText = MakeText(badge.bestTag.transform, "Text", new Color(0.16f, 0.1f, 0f, 1f));
            badge.tagText.text = "BEST";
            badge.tagText.fontSizeMax = 18f;

            badge.letter = MakeText(badge.plate.transform, "Letter", Color.white);
            return badge;
        }

        public void Show(Grade grade, PickMark mark = PickMark.None)
        {
            bool showLetter = Plugin.ShowLetter.Value;
            bool showBorder = Plugin.ShowBorder.Value;
            BestPickMarker style = Plugin.BestPick.Value;
            bool scrap = mark == PickMark.Scrap;
            bool best = mark == PickMark.Best || scrap;
            bool showOutline = best && style == BestPickMarker.PulsingOutline;
            bool showTag = best && style == BestPickMarker.BestTag;
            bool showStar = best && style == BestPickMarker.Star;
            bool showDim = mark == PickMark.Other && style == BestPickMarker.DimOthers;

            bool visible = grade != Grade.None && Plugin.Enabled.Value &&
                (showLetter || showBorder || showOutline || showTag || showStar || showDim);
            gameObject.SetActive(visible);
            if (!visible) return;

            transform.SetAsLastSibling(); // draw above the icon and anything added after us
            ApplyStyle(Plugin.HighVisibility.Value);
            Color color = GradeStyle.ColorOf(grade);
            border.enabled = showBorder;
            border.color = color;
            plate.gameObject.SetActive(showLetter);
            letter.text = grade.ToString();
            letter.color = color;
            star.gameObject.SetActive(showStar);
            bestTag.gameObject.SetActive(showTag);
            outline.SetActive(showOutline);
            // Gold for the best pick, red for the item to scrap. Pulse only changes alpha, so set the color here.
            Color markColor = scrap ? Red : Gold;
            SetRgb(glow, markColor);
            SetRgb(ring, markColor);
            bestTag.color = markColor;
            tagText.text = scrap ? "SCRAP" : "BEST";
            star.color = scrap ? Red : new Color(1f, 0.9f, 0.3f, 1f);
            dim.gameObject.SetActive(showDim);
        }

        // Default is the slim look; high visibility is a thicker border and a larger letter.
        private void ApplyStyle(bool high)
        {
            border.sprite = high ? Sprites.ThickFrame : Sprites.ThinFrame;
            if (high) Stretch(plate.rectTransform, new Vector2(0.64f, 0.02f), new Vector2(0.98f, 0.36f));
            else Stretch(plate.rectTransform, new Vector2(0.71f, 0.03f), new Vector2(0.97f, 0.29f));
            letter.fontSizeMax = high ? 40f : 30f;
            tagText.fontSizeMax = high ? 24f : 18f;
        }

        private static void SetRgb(Image image, Color color)
        {
            color.a = image.color.a;
            image.color = color;
        }

        public static void Hide(RectTransform icon)
        {
            Transform existing = icon ? icon.Find(ObjectName) : null;
            if (existing) existing.gameObject.SetActive(false);
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static HGTextMeshProUGUI MakeText(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            HGTextMeshProUGUI text = go.AddComponent<HGTextMeshProUGUI>();
            if (!text.font && HGTextMeshProUGUI.defaultLanguageFont) text.font = HGTextMeshProUGUI.defaultLanguageFont;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = 6f;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.raycastTarget = false;
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    // Slow breathing of the best-pick outline. Unscaled time, because menus can pause the game.
    internal sealed class Pulse : MonoBehaviour
    {
        private const float Period = 1.4f;
        private Image glow, ring;

        public void Init(Image glowImage, Image ringImage)
        {
            glow = glowImage;
            ring = ringImage;
        }

        private void Update()
        {
            float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (2f * Mathf.PI / Period));
            SetAlpha(glow, Mathf.Lerp(0.25f, 0.9f, t));
            SetAlpha(ring, Mathf.Lerp(0.6f, 1f, t));
        }

        private static void SetAlpha(Image image, float alpha)
        {
            if (!image) return;
            Color c = image.color;
            c.a = alpha;
            image.color = c;
        }
    }

    // Sprites are drawn in code so the mod needs no asset bundle.
    internal static class Sprites
    {
        private static Sprite thinFrame, thickFrame, plate, star, glow;

        public static Sprite ThinFrame => thinFrame ? thinFrame : (thinFrame = MakeFrame(2));
        public static Sprite ThickFrame => thickFrame ? thickFrame : (thickFrame = MakeFrame(3));
        public static Sprite Plate => plate ? plate : (plate = MakePlate());
        public static Sprite Star => star ? star : (star = MakeStar());
        public static Sprite Glow => glow ? glow : (glow = MakeGlow());

        // Soft ring for the outline glow: brightest 10px in from the edge (where the icon's edge sits once
        // stretched 10px past it), fading outward and quickly inward. 9-sliced.
        private static Sprite MakeGlow()
        {
            const int size = 48;
            const float ringAt = 10f;
            Texture2D tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y)) + 0.5f;
                    float d = edge - ringAt;
                    float alpha = d < 0f ? Mathf.Exp(-d * d / 18f) : Mathf.Exp(-d * d / 4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
        }

        // White ring with a soft inner edge, 9-sliced so it keeps its width at any size.
        private static Sprite MakeFrame(int width)
        {
            const int size = 32;
            Texture2D tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    float alpha = edge < width ? 1f : edge == width ? 0.35f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(width + 1, width + 1, width + 1, width + 1));
        }

        // Rounded square for the letter background and the BEST tag.
        private static Sprite MakePlate()
        {
            const int size = 32;
            const float radius = 7f;
            Texture2D tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();
            // Border keeps the corners round when sliced (the BEST tag); the letter plate draws it unsliced.
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        // Five-pointed star with a dark outline, 4x4 supersampled for smooth edges.
        private static Sprite MakeStar()
        {
            const int size = 64;
            Vector2[] outer = StarPolygon(size / 2f, size / 2f, 31f, 13f);
            Vector2[] inner = StarPolygon(size / 2f, size / 2f, 25f, 10.5f);
            Color outline = new Color(0.15f, 0.09f, 0f, 1f);
            Texture2D tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                        {
                            float px = x + (sx + 0.5f) / 4f, py = y + (sy + 0.5f) / 4f;
                            Color c = Inside(inner, px, py) ? Color.white : Inside(outer, px, py) ? outline : Color.clear;
                            sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    sum /= 16f;
                    tex.SetPixel(x, y, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Vector2[] StarPolygon(float cx, float cy, float outerRadius, float innerRadius)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? outerRadius : innerRadius;
                points[i] = new Vector2(cx + r * Mathf.Cos(angle), cy + r * Mathf.Sin(angle));
            }
            return points;
        }

        // Even-odd point-in-polygon test.
        private static bool Inside(Vector2[] polygon, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                if ((polygon[i].y > y) != (polygon[j].y > y) &&
                    x < (polygon[j].x - polygon[i].x) * (y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                    inside = !inside;
            return inside;
        }

        private static Texture2D NewTexture(int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
    }
}
