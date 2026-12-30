using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public class GameResultUI
    {
        private readonly TMP_FontAsset font;

        private static readonly Color warnaBiru =
            new Color32(23, 121, 189, 255);

        private static readonly Color warnaJudul =
            new Color32(32, 107, 150, 255);

        private static readonly Color warnaAbu =
            new Color32(116, 133, 145, 255);

        private static readonly Color warnaBorder =
            new Color32(184, 202, 213, 255);

        private static Sprite spriteBulat;
        private RectTransform root;
        private TextMeshProUGUI skor;

        public GameResultUI(
            Transform parent,
            TMP_FontAsset font,
            Action kembali,
            Action mainLagi)
        {
            this.font = font;

            BuatPopup(parent, kembali, mainLagi);
        }

        private void BuatPopup(
            Transform parent,
            Action kembali,
            Action mainLagi)
        {
            root = Panel("GameResultUI", parent,
                Vector2.zero, Vector2.one);

            var latar = root.gameObject.AddComponent<Image>();
            latar.color = Color.clear;
            latar.raycastTarget = true;

            var holder = Panel("AreaPopup", root,
                new Vector2(.11f, .12f),
                new Vector2(.89f, .88f));

            var kartu = Kotak("PopupSkor", holder,
                Vector2.zero, Vector2.one, Color.white);

            var aspect = kartu.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 540f / 306f;

            Teks("Judul", kartu.rectTransform,
                "Kamu Hebat",
                new Vector2(.06f, .76f),
                new Vector2(.94f, .96f),
                64f, warnaJudul, true);

            Teks("LabelSkor", kartu.rectTransform,
                "Skor Akhir",
                new Vector2(.10f, .62f),
                new Vector2(.90f, .76f),
                38f, warnaAbu, false);

            var areaSkor = Kotak("BorderSkor",
                kartu.rectTransform,
                new Vector2(.23f, .34f),
                new Vector2(.77f, .58f),
                warnaBorder);

            var isiSkor = Kotak("AreaSkor",
                areaSkor.rectTransform,
                Vector2.zero, Vector2.one, Color.white);

            isiSkor.rectTransform.offsetMin = new Vector2(2f, 2f);
            isiSkor.rectTransform.offsetMax = new Vector2(-2f, -2f);

            skor = Teks("NilaiSkor",
                isiSkor.rectTransform,
                "0 / 5",
                new Vector2(.05f, .05f),
                new Vector2(.95f, .95f),
                62f, warnaJudul, true);

            skor.richText = true;

            BuatTombol(
                "KembaliKeMenu",
                kartu.rectTransform,
                new Vector2(.09f, .10f),
                new Vector2(.47f, .25f),
                "Kembali ke Menu",
                true,
                kembali);

            BuatTombol(
                "MainLagi",
                kartu.rectTransform,
                new Vector2(.53f, .10f),
                new Vector2(.91f, .25f),
                "Main Lagi",
                false,
                mainLagi);

            root.gameObject.SetActive(false);
        }

        private void BuatTombol(
            string nama,
            Transform parent,
            Vector2 min,
            Vector2 max,
            string judul,
            bool outline,
            Action klik)
        {
            var gambar = Kotak(nama, parent,
                min, max, warnaBiru);

            gambar.raycastTarget = true;

            RectTransform areaTeks = gambar.rectTransform;

            if (outline)
            {
                var isi = Kotak("IsiTombol",
                    gambar.rectTransform,
                    Vector2.zero, Vector2.one,
                    Color.white);

                isi.rectTransform.offsetMin =
                    new Vector2(2f, 2f);

                isi.rectTransform.offsetMax =
                    new Vector2(-2f, -2f);

                areaTeks = isi.rectTransform;
            }

            var tombol = gambar.gameObject.AddComponent<Button>();
            tombol.targetGraphic = gambar;
            tombol.transition = Selectable.Transition.None;
            tombol.onClick.AddListener(() => klik?.Invoke());

            Teks("Label", areaTeks,
                judul,
                new Vector2(.04f, .04f),
                new Vector2(.96f, .96f),
                34f,
                outline ? warnaBiru : Color.white,
                !outline);
        }

        public void Tampilkan(int benar, int total)
        {
            skor.text =
                $"<color=#206B96>{benar}</color>" +
                $"<color=#829BAA> / {total}</color>";

            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
        }

        public void Sembunyikan()
        {
            root.gameObject.SetActive(false);
        }

        private static RectTransform Panel(
            string nama,
            Transform parent,
            Vector2 min,
            Vector2 max)
        {
            var obj = new GameObject(nama, typeof(RectTransform));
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
            var gambar = rect.gameObject.AddComponent<Image>();

            gambar.color = warna;
            gambar.sprite = BuatSpriteBulat();
            gambar.type = Image.Type.Sliced;
            gambar.raycastTarget = false;

            return gambar;
        }

        private TextMeshProUGUI Teks(
            string nama,
            Transform parent,
            string isi,
            Vector2 min,
            Vector2 max,
            float ukuran,
            Color warna,
            bool bold)
        {
            var rect = Panel(nama, parent, min, max);
            var teks = rect.gameObject.AddComponent<TextMeshProUGUI>();

            if (font != null)
                teks.font = font;

            teks.text = isi;
            teks.color = warna;
            teks.alignment = TextAlignmentOptions.Center;
            teks.fontSize = ukuran;
            teks.enableAutoSizing = true;
            teks.fontSizeMin = 14f;
            teks.fontSizeMax = ukuran;
            teks.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            teks.raycastTarget = false;

            return teks;
        }

        private static Sprite BuatSpriteBulat()
        {
            if (spriteBulat != null)
                return spriteBulat;

            float radius = 16f;

            var tex = new Texture2D(
                64, 64, TextureFormat.RGBA32, false);

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = Mathf.Max(0f,
                        Mathf.Abs(x - 31.5f) - (32f - radius));

                    float dy = Mathf.Max(0f,
                        Mathf.Abs(y - 31.5f) - (32f - radius));

                    float alpha = Mathf.Clamp01(
                        radius + .5f -
                        Mathf.Sqrt(dx * dx + dy * dy));

                    tex.SetPixel(x, y,
                        new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();

            spriteBulat = Sprite.Create(
                tex,
                new Rect(0, 0, 64, 64),
                new Vector2(.5f, .5f),
                100f, 0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));

            return spriteBulat;
        }
    }
}