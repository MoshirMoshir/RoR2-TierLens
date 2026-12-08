using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TierLens
{
    // A colored border around an item icon plus the grade letter on a small plate in its bottom-right corner.
    internal sealed class GradeBadge : MonoBehaviour
    {
        private const string ObjectName = "TierLensBadge";

        private Image border;
        private Image plate;
        private HGTextMeshProUGUI letter;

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
            badge.border = MakeImage(go.transform, "Border", Sprites.Frame);
            badge.border.type = Image.Type.Sliced;
            Stretch(badge.border.rectTransform, Vector2.zero, Vector2.one);

            badge.plate = MakeImage(go.transform, "Plate", Sprites.Plate);
            badge.plate.color = new Color(0.05f, 0.05f, 0.07f, 0.85f);
            Stretch(badge.plate.rectTransform, new Vector2(0.64f, 0.02f), new Vector2(0.98f, 0.36f));

            GameObject textGo = new GameObject("Letter", typeof(RectTransform));
            textGo.transform.SetParent(badge.plate.transform, false);
            badge.letter = textGo.AddComponent<HGTextMeshProUGUI>();
            if (!badge.letter.font && HGTextMeshProUGUI.defaultLanguageFont) badge.letter.font = HGTextMeshProUGUI.defaultLanguageFont;
            badge.letter.alignment = TextAlignmentOptions.Center;
            badge.letter.enableWordWrapping = false;
            badge.letter.enableAutoSizing = true;
            badge.letter.fontSizeMin = 8f;
            badge.letter.fontSizeMax = 40f;
            badge.letter.fontStyle = FontStyles.Bold;
            badge.letter.raycastTarget = false;
            Stretch(badge.letter.rectTransform, Vector2.zero, Vector2.one);
            return badge;
        }

        public void Show(Grade grade)
        {
            bool showLetter = Plugin.ShowLetter.Value;
            bool showBorder = Plugin.ShowBorder.Value;
            bool visible = grade != Grade.None && Plugin.Enabled.Value && (showLetter || showBorder);
            gameObject.SetActive(visible);
            if (!visible) return;

            transform.SetAsLastSibling(); // draw above the icon and anything added after us
            Color color = GradeStyle.ColorOf(grade);
            border.enabled = showBorder;
            border.color = color;
            plate.gameObject.SetActive(showLetter);
            letter.text = grade.ToString();
            letter.color = color;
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

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    // Sprites are drawn in code so the mod needs no asset bundle.
    internal static class Sprites
    {
        private static Sprite frame, plate;

        public static Sprite Frame => frame ? frame : (frame = MakeFrame());
        public static Sprite Plate => plate ? plate : (plate = MakePlate());

        // White ring, 3px wide with a soft inner edge, 9-sliced so it stays thin at any size.
        private static Sprite MakeFrame()
        {
            const int size = 32, width = 3;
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

        // Rounded square for the letter background.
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
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Texture2D NewTexture(int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
    }
}
