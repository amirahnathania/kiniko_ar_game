using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public class CalibrationButtonUI
    {
        private readonly TMP_FontAsset font;
        private readonly Sprite backgroundTombol;
        private readonly Color warnaBiru;

        private GameObject panel;
        private Button tombolMulai;
        private Image gambarMulai;
        private TextMeshProUGUI teksMulai;
        private static Sprite spriteBulat;

        public CalibrationButtonUI(
            Transform parent,
            TMP_FontAsset font,
            Sprite backgroundTombol,
            Color warnaBiru,
            UnityAction batal,
            UnityAction mulaiBermain)
        {
            this.font = font;
            this.backgroundTombol = backgroundTombol != null
                ? backgroundTombol
                : BuatSpriteBulat();

            this.warnaBiru = warnaBiru;

            BuatPanel(parent, batal, mulaiBermain);
        }

        private static Sprite BuatSpriteBulat()
        {
            if (spriteBulat != null) return spriteBulat;

            float radius = 10f;

            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - 31.5f) - (32f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - 31.5f) - (32f - radius));

                    float alpha = Mathf.Clamp01(
                        radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();

            spriteBulat = Sprite.Create(tex, new Rect(0, 0, 64, 64),
                new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));

            return spriteBulat;
        }

        private void BuatPanel(Transform parent,
            UnityAction batal, UnityAction mulaiBermain)
        {
            panel = new GameObject("PanelTombolKalibrasi", typeof(RectTransform));
            panel.transform.SetParent(parent, false);

            AturRect((RectTransform)panel.transform,
                new Vector2(0.31f, 0.17f), new Vector2(0.69f, 0.25f));

            Button tombolBatal = BuatTombol(
                "Batal", new Vector2(0f, 0f), new Vector2(0.485f, 1f),
                out Image gambarBatal, out TextMeshProUGUI teksBatal);

            gambarBatal.color = Color.white;
            teksBatal.color = warnaBiru;
            tombolBatal.onClick.AddListener(batal);

            tombolMulai = BuatTombol(
                "Mulai Bermain", new Vector2(0.515f, 0f), new Vector2(1f, 1f),
                out gambarMulai, out teksMulai);

            tombolMulai.onClick.AddListener(mulaiBermain);
            panel.transform.SetAsLastSibling();
        }

        private Button BuatTombol(string judul, Vector2 min, Vector2 max,
            out Image gambar, out TextMeshProUGUI teks)
        {
            GameObject go = new GameObject(judul,
                typeof(RectTransform), typeof(Image), typeof(Button));

            go.transform.SetParent(panel.transform, false);
            AturRect((RectTransform)go.transform, min, max);

            gambar = go.GetComponent<Image>();
            gambar.color = Color.white;

            if (backgroundTombol != null)
            {
                gambar.sprite = backgroundTombol;
                gambar.type = backgroundTombol.border.sqrMagnitude > 0f
                    ? Image.Type.Sliced : Image.Type.Simple;
            }

            Button tombol = go.GetComponent<Button>();
            tombol.targetGraphic = gambar;

            tombol.transition = Selectable.Transition.None;

            GameObject label = new GameObject("Text", typeof(RectTransform),
                typeof(TextMeshProUGUI));

            label.transform.SetParent(go.transform, false);
            teks = label.GetComponent<TextMeshProUGUI>();

            AturRect(teks.rectTransform, Vector2.zero, Vector2.one);
            teks.rectTransform.offsetMin = new Vector2(8f, 4f);
            teks.rectTransform.offsetMax = new Vector2(-8f, -4f);

            if (font != null) teks.font = font;

            teks.text = judul;
            teks.alignment = TextAlignmentOptions.Center;
            teks.enableAutoSizing = true;
            teks.fontSizeMin = 16f;
            teks.fontSizeMax = 34f;
            teks.color = warnaBiru;
            teks.raycastTarget = false;

            return tombol;
        }

        private static void AturRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public void PerbaruiTombol(bool siap)
        {
            tombolMulai.interactable = siap;
            gambarMulai.color = siap ? warnaBiru : Color.white;
            teksMulai.color = siap ? Color.white : warnaBiru;
        }

        public void Sembunyikan()
        {
            panel.SetActive(false);
        }
    }
}