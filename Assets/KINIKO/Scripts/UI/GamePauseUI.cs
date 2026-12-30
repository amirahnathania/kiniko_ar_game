using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public class GamePauseUI
    {
        private readonly TMP_FontAsset font;
        private readonly Sprite roundedSprite;
        private readonly Color warnaBiru;
        private readonly Color warnaTeks;

        private static readonly Sprite[] ikonCache = new Sprite[3];

        public RectTransform Root { get; private set; }

        public GamePauseUI(
            Transform parent,
            TMP_FontAsset font,
            Sprite roundedSprite,
            Color warnaBiru,
            Color warnaTeks,
            Action menu,
            Action lanjut,
            Action ulangi)
        {
            this.font = font;
            this.roundedSprite = roundedSprite;
            this.warnaBiru = warnaBiru;
            this.warnaTeks = warnaTeks;

            BuatPopup(parent, menu, lanjut, ulangi);
        }

        private void BuatPopup(
            Transform parent,
            Action menu,
            Action lanjut,
            Action ulangi)
        {
            Root = Kotak("MenuPause", parent,
                new Vector2(.24f, .27f),
                new Vector2(.76f, .73f),
                Color.white).rectTransform;

            Teks("Judul", Root,
                "Permainan Dijeda",
                new Vector2(.05f, .67f),
                new Vector2(.95f, .94f),
                52f, warnaTeks);

            BuatTombol("Menu", Root,
                new Vector2(.07f, .17f),
                new Vector2(.30f, .60f),
                0, menu);

            BuatTombol("Lanjut", Root,
                new Vector2(.385f, .17f),
                new Vector2(.615f, .60f),
                1, lanjut);

            BuatTombol("Ulangi", Root,
                new Vector2(.70f, .17f),
                new Vector2(.93f, .60f),
                2, ulangi);
        }

        private void BuatTombol(
            string nama,
            Transform parent,
            Vector2 min,
            Vector2 max,
            int jenisIkon,
            Action klik)
        {
            var gambar = Kotak(nama, parent,
                min, max, warnaBiru);

            gambar.raycastTarget = true;

            var button = gambar.gameObject.AddComponent<Button>();
            button.targetGraphic = gambar;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => klik?.Invoke());

            var areaIkon = Panel("Ikon",
                gambar.rectTransform,
                new Vector2(.26f, .42f),
                new Vector2(.74f, .92f));

            var ikon = areaIkon.gameObject.AddComponent<Image>();
            ikon.sprite = BuatIkon(jenisIkon);
            ikon.color = Color.white;
            ikon.preserveAspect = true;
            ikon.raycastTarget = false;

            Teks("Label", gambar.rectTransform,
                nama,
                new Vector2(.04f, .07f),
                new Vector2(.96f, .42f),
                34f, Color.white);
        }

        private static Sprite BuatIkon(int jenis)
        {
            if (ikonCache[jenis] != null)
                return ikonCache[jenis];

            const int ukuran = 96;

            var tex = new Texture2D(
                ukuran, ukuran, TextureFormat.RGBA32, false);

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < ukuran; y++)
            {
                for (int x = 0; x < ukuran; x++)
                {
                    Vector2 p = new Vector2(
                        (x + .5f) / ukuran,
                        (y + .5f) / ukuran);

                    float jarak = 10f;

                    if (jenis == 0)
                    {
                        // Ikon rumah / menu
                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.15f, .52f),
                            new Vector2(.50f, .84f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.50f, .84f),
                            new Vector2(.85f, .52f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.25f, .60f),
                            new Vector2(.25f, .18f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.75f, .60f),
                            new Vector2(.75f, .18f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.25f, .18f),
                            new Vector2(.75f, .18f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.42f, .18f),
                            new Vector2(.42f, .43f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.42f, .43f),
                            new Vector2(.58f, .43f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            new Vector2(.58f, .43f),
                            new Vector2(.58f, .18f)));
                    }
                    else if (jenis == 1)
                    {
                        // Ikon play
                        Vector2 a = new Vector2(.30f, .15f);
                        Vector2 b = new Vector2(.30f, .85f);
                        Vector2 c = new Vector2(.80f, .50f);

                        jarak = Mathf.Min(
                            JarakGaris(p, a, b),
                            Mathf.Min(
                                JarakGaris(p, b, c),
                                JarakGaris(p, c, a)));
                    }
                    else
                    {
                        // Ikon ulangi
                        Vector2 pusat = new Vector2(.50f, .48f);
                        Vector2 arah = p - pusat;

                        float sudut = Mathf.Atan2(arah.y, arah.x)
                            * Mathf.Rad2Deg;

                        if (sudut <= 70f || sudut >= 125f)
                        {
                            jarak = Mathf.Abs(arah.magnitude - .29f);
                        }

                        Vector2 ujung = new Vector2(.60f, .75f);

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            ujung, new Vector2(.76f, .78f)));

                        jarak = Mathf.Min(jarak, JarakGaris(p,
                            ujung, new Vector2(.66f, .59f)));
                    }

                    float alpha = Mathf.Clamp01(
                        (.032f - jarak) * ukuran);

                    tex.SetPixel(x, y,
                        new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();

            ikonCache[jenis] = Sprite.Create(
                tex,
                new Rect(0, 0, ukuran, ukuran),
                new Vector2(.5f, .5f));

            return ikonCache[jenis];
        }

        private static float JarakGaris(
            Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;

            float t = Mathf.Clamp01(
                Vector2.Dot(p - a, ab) /
                Mathf.Max(.0001f, ab.sqrMagnitude));

            return Vector2.Distance(p, a + ab * t);
        }

        private static RectTransform Panel(
            string nama,
            Transform parent,
            Vector2 min,
            Vector2 max)
        {
            var obj = new GameObject(
                nama, typeof(RectTransform));

            obj.transform.SetParent(parent, false);

            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return rect;
        }

        private Image Kotak(
            string nama,
            Transform parent,
            Vector2 min,
            Vector2 max,
            Color warna)
        {
            var rect = Panel(nama, parent, min, max);
            var img = rect.gameObject.AddComponent<Image>();

            img.color = warna;
            img.raycastTarget = false;

            if (roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
            }

            return img;
        }

        private TextMeshProUGUI Teks(
            string nama,
            Transform parent,
            string isi,
            Vector2 min,
            Vector2 max,
            float ukuran,
            Color warna)
        {
            var rect = Panel(nama, parent, min, max);
            var teks = rect.gameObject
                .AddComponent<TextMeshProUGUI>();

            if (font != null)
                teks.font = font;

            teks.text = isi;
            teks.color = warna;
            teks.alignment = TextAlignmentOptions.Center;
            teks.fontSize = ukuran;
            teks.enableAutoSizing = true;
            teks.fontSizeMin = 14f;
            teks.fontSizeMax = ukuran;
            teks.fontStyle = FontStyles.Bold;
            teks.raycastTarget = false;

            return teks;
        }
    }
}