using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public sealed class GameHeaderUI : IDisposable
    {
        private readonly TMP_FontAsset font;
        private readonly Action pauseAction;
        private readonly RectTransform areaInformasi;
        private RectTransform kartuSoal;
        private static readonly Color warnaBiruInformasi = new Color32(21, 107, 182, 255);
        private static readonly Color warnaTeksInformasi = new Color32(35, 38, 56, 255);
        private TextMeshProUGUI pertanyaan, progres, timer;
        private Image gambarSoal;
        private Image[] hati;
        private Sprite heartSprite, roundedSprite;
        private Texture2D heartTexture, roundedTexture;
        private bool sudahDibuang;

        public RectTransform Root => areaInformasi;
        public Sprite RoundedSprite => roundedSprite;

        public GameHeaderUI(Transform parent, TMP_FontAsset font, int jumlahNyawa,
            Action pause, float batasBawah = .78f)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            this.font = font;
            pauseAction = pause;

            heartTexture = BuatTeksturHati();
            heartSprite = Sprite.Create(heartTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
            roundedTexture = BuatTeksturBulat();
            roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));

            areaInformasi = Kotak("AreaInformasi", parent,
                new Vector2(0f, batasBawah), Vector2.one,
                new Color32(194,222,240,255), false).rectTransform;

            BuatHUD(Mathf.Clamp(jumlahNyawa, 1, 15));
            BuatKartuSoal();
        }

        public void Tampilkan(bool tampil)
        {
            areaInformasi.gameObject.SetActive(tampil);
        }

        public void TampilkanSoal(string teksSoal, Sprite gambar, int nomor, int total)
        {
            pertanyaan.text = teksSoal;
            progres.text = $"Soal {nomor}/{total}";
            bool adaGambar = gambar != null;
            gambarSoal.sprite = gambar;
            gambarSoal.gameObject.SetActive(adaGambar);
            Tempat(pertanyaan.rectTransform, new Vector2(.035f,.045f),
                new Vector2(.965f, adaGambar ? .42f : .84f));
        }

        public void SetNyawa(int jumlah)
        {
            for (int i = 0; i < hati.Length; i++)
                hati[i].color = i < jumlah ? new Color32(228,64,89,255) : new Color32(145,145,150,255);
        }

        public void SetTimer(float sisa)
        {
            int detik = Mathf.Max(0, Mathf.CeilToInt(sisa));
            timer.text = $"{detik / 60:00}:{detik % 60:00}";
        }

        public void AturBatasBawah(float batasHeader, float kiri = 0f, float kanan = 1f)
        {
            Vector2 minHeader = new Vector2(kiri, batasHeader);
            Vector2 maxHeader = new Vector2(kanan, 1f);

            if (areaInformasi.anchorMin != minHeader ||
                areaInformasi.anchorMax != maxHeader)
                Tempat(areaInformasi, minHeader, maxHeader);
        }

        public void AturKartuSoal()
        {
            Tempat(kartuSoal, new Vector2(.185f,.08f), new Vector2(.815f,.82f));
        }

        private void BuatHUD(int jumlahNyawa)
        {
            var p = Tombol("Pause", areaInformasi, new Vector2(.055f,.24f), new Vector2(.125f,.76f),
                warnaBiruInformasi, "", 40, () => pauseAction?.Invoke());
            var pRect = p.GetComponent<RectTransform>();
            Kotak("GarisKiri", pRect, new Vector2(.32f,.23f), new Vector2(.44f,.77f), Color.white);
            Kotak("GarisKanan", pRect, new Vector2(.56f,.23f), new Vector2(.68f,.77f), Color.white);

            hati = new Image[jumlahNyawa];
            float start = .83f, space = .155f / jumlahNyawa;
            for (int i = 0; i < hati.Length; i++)
            {
                float x = start + i * space;
                hati[i] = Kotak("Nyawa" + (i + 1), areaInformasi, new Vector2(x,.50f),
                    new Vector2(x + space * .85f,.91f), Color.white, false);
                hati[i].sprite = heartSprite;
                hati[i].preserveAspect = true;
            }

            var t = Kotak("Timer", areaInformasi, new Vector2(.83f,.10f), new Vector2(.985f,.44f), Color.white);
            timer = Teks("Waktu", t.rectTransform, "01:00", Vector2.zero, Vector2.one, 48, warnaTeksInformasi);
        }

        private void BuatKartuSoal()
        {
            var panel = Kotak("KartuSoal", areaInformasi, new Vector2(.185f,.08f),
                new Vector2(.815f,.82f), Color.white);
            panel.pixelsPerUnitMultiplier = .70f;
            kartuSoal = panel.rectTransform;

            var badge = Kotak("BadgeSoal", kartuSoal, new Vector2(.34f,.875f), new Vector2(.66f,1.23f), warnaBiruInformasi);
            badge.pixelsPerUnitMultiplier = .50f;
            progres = Teks("NomorSoal", badge.rectTransform, "", new Vector2(.04f,.05f), new Vector2(.96f,.95f), 34, Color.white);
            pertanyaan = Teks("Pertanyaan", kartuSoal, "", new Vector2(.035f,.045f), new Vector2(.965f,.84f), 50, warnaTeksInformasi);
            gambarSoal = Kotak("GambarSoal", kartuSoal, new Vector2(.38f,.44f), new Vector2(.62f,.84f), Color.white, false);
            gambarSoal.preserveAspect = true;
            gambarSoal.gameObject.SetActive(false);
        }

        private static RectTransform Panel(string nama, Transform parent, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(nama, typeof(RectTransform));
            obj.transform.SetParent(parent,false);
            var rect = obj.GetComponent<RectTransform>();
            Tempat(rect,min,max);
            return rect;
        }

        private Image Kotak(string nama, Transform parent, Vector2 min, Vector2 max, Color warna, bool bulat = true)
        {
            var rect = Panel(nama,parent,min,max);
            var img = rect.gameObject.AddComponent<Image>();
            img.color = warna;
            img.raycastTarget = false;
            if (bulat && roundedSprite != null)
            {
                img.sprite = roundedSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        private GameObject Tombol(string nama, Transform parent, Vector2 min, Vector2 max,
            Color warna, string teks, float ukuran, Action klik)
        {
            var img = Kotak(nama,parent,min,max,warna);
            img.raycastTarget = true;
            Button button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => klik?.Invoke());
            if (!string.IsNullOrEmpty(teks))
                Teks("Label",img.rectTransform,teks,new Vector2(.04f,.04f),new Vector2(.96f,.96f),ukuran,Color.white);
            return img.gameObject;
        }

        private TextMeshProUGUI Teks(string nama, Transform parent, string isi,
            Vector2 min, Vector2 max, float ukuran, Color warna)
        {
            var rect = Panel(nama,parent,min,max);
            var teks = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) teks.font = font;
            teks.text = isi;
            teks.color = warna;
            teks.alignment = TextAlignmentOptions.Center;
            teks.fontSize = ukuran;
            teks.enableAutoSizing = true;
            teks.fontSizeMin = 14;
            teks.fontSizeMax = ukuran;
            teks.overflowMode = TextOverflowModes.Ellipsis;
            teks.raycastTarget = false;
            return teks;
        }

        private static void Tempat(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Texture2D BuatTeksturHati()
        {
            var tex = new Texture2D(
                64, 64, TextureFormat.RGBA32, false
            );

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float alpha = 0f;

                    for (int sy = 0; sy < 4; sy++)
                    {
                        for (int sx = 0; sx < 4; sx++)
                        {
                            float px =
                                (x + (sx + 0.5f) / 4f - 32f) / 24f;

                            float py =
                                (y + (sy + 0.5f) / 4f - 29f) / 24f;

                            float a = px * px + py * py - 1f;

                            float v = a * a * a
                                - px * px * py * py * py;

                            if (v <= 0f)
                                alpha += 1f / 16f;
                        }
                    }

                    tex.SetPixel(
                        x, y, new Color(1f, 1f, 1f, alpha)
                    );
                }
            }

            tex.Apply();
            return tex;
        }
        private static Texture2D BuatTeksturBulat()
        {
            var tex = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y=0;y<64;y++) for(int x=0;x<64;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-31.5f)-15.5f);
                float dy=Mathf.Max(0,Mathf.Abs(y-31.5f)-15.5f);
                float alpha=Mathf.Clamp01(16.5f-Mathf.Sqrt(dx*dx+dy*dy));
                tex.SetPixel(x,y,new Color(1,1,1,alpha));
            }
            tex.Apply();
            return tex;
        }

        public void Dispose()
        {
            if (sudahDibuang) return;
            sudahDibuang = true;
            if (areaInformasi != null) UnityEngine.Object.Destroy(areaInformasi.gameObject);
            if (heartSprite != null) UnityEngine.Object.Destroy(heartSprite);
            if (heartTexture != null) UnityEngine.Object.Destroy(heartTexture);
            if (roundedSprite != null) UnityEngine.Object.Destroy(roundedSprite);
            if (roundedTexture != null) UnityEngine.Object.Destroy(roundedTexture);
        }
    }
}
