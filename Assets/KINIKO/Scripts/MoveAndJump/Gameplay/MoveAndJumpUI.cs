using System;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // UI permanen: tidak mengambil data dari database atau dari soal demo.
    // Game manager mengirimkan pertanyaan, jawaban, nyawa, timer, dan status.
    public class MoveAndJumpUI : MonoBehaviour
    {
        [Header("Area tampilan")]
        [SerializeField] private RectTransform areaWebcam;
        [SerializeField] private bool sesuaikanRasioKamera = true;
        [SerializeField] private float rasioKameraCadangan = 16f / 9f;
        [SerializeField, Range(0.01f, 0.15f)] private float marginHorizontal = 0.045f;
        [SerializeField, Range(0.01f, 0.15f)] private float marginVertikal = 0.055f;

        [Header("Model 3D")]
        [SerializeField] private GameObject modelBubble;
        [SerializeField] private Material materialBubble;
        [SerializeField] private TMP_FontAsset font;

        [Header("Warna")]
        [SerializeField] private Color warnaNetral = new Color32(175, 188, 201, 255);
        [SerializeField] private Color warnaTerpilih = new Color32(23, 121, 189, 255);
        [SerializeField] private Color warnaTeks = new Color32(35, 42, 54, 255);
        [SerializeField] private Color warnaBenar = new Color32(35, 169, 108, 255);
        [SerializeField] private Color warnaSalah = new Color32(201, 65, 74, 255);

        private GameObject canvasObject;
        private RectTransform viewport, game, kartuSoal, menuRoot, menuPause, menuKonfirmasi;
        private RectTransform kotakCek;
        private RectTransform areaInformasi;
        // Cadangan posisi batas header ketika RectTransform Body belum siap.
        private const float BatasBawahHeaderCadangan = .78f;
        // Warna khusus header, independen dari warna bubble jawaban.
        private static readonly Color warnaBiruInformasi = new Color32(21, 107, 182, 255);
        private static readonly Color warnaTeksInformasi = new Color32(35, 38, 56, 255);
        private TextMeshProUGUI pertanyaan, progres, jawabanKiri, jawabanKanan, timer, info, countdown;
        private Image gambarSoal;
        private Image[] hati;
        private Sprite heartSprite, roundedSprite;
        private Texture2D heartTexture, roundedTexture;
        private Rect viewportPixels;
        private BubbleStage stage;
        private int pilihan = -1;
        private bool adaGambar;
        private bool sudahDibuat;
        private bool tataLetakKotor = true;
        private Rect kotakTerakhir;
        private static readonly Vector3[] cornersBuffer = new Vector3[4];
        private static readonly Vector2[] posisiKartu =
        {
            new Vector2(.5f,.975f), new Vector2(.32f,.81f),
            new Vector2(.68f,.755f), new Vector2(.32f,.75f),
            new Vector2(.68f,.81f), new Vector2(.5f,.75f)
        };
        private Action pauseAction, lanjutAction, ulangAction, menuAction;

        public bool Siapkan(RectTransform kotak, int jumlahNyawa, Action pause,
            Action lanjut, Action ulang, Action kembali)
        {
            if (sudahDibuat) return true;
            if (areaWebcam == null)
            {
                Debug.LogError("MoveAndJumpUI: isi Area Webcam dengan RectTransform tampilan kamera.");
                return false;
            }
            if (modelBubble == null)
            {
                Debug.LogError("MoveAndJumpUI: isi Model Bubble dengan asset moveandjumpbubble.fbx.");
                return false;
            }

            Mesh mesh = CariMeshBubble(modelBubble);
            if (mesh == null)
            {
                Debug.LogError("MoveAndJumpUI: mesh BubbleSquare tidak ditemukan pada FBX.");
                return false;
            }

            kotakCek = kotak;
            pauseAction = pause;
            lanjutAction = lanjut;
            ulangAction = ulang;
            menuAction = kembali;
            stage = new BubbleStage(mesh, materialBubble, warnaNetral);

            canvasObject = new GameObject("CanvasMoveAndJumpUI", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 101;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            viewport = Panel("AreaAmanWebcam", canvasObject.transform, Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<RectMask2D>();
            game = Panel("Gameplay", viewport, Vector2.zero, Vector2.one);

            heartTexture = BuatTeksturHati();
            heartSprite = Sprite.Create(heartTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
            roundedTexture = BuatTeksturBulat();
            roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));

            // Header berdiri sendiri, di luar viewport webcam dan RectMask2D.
            // Latar solid, memenuhi tepi layar tanpa celah/sudut transparan.
            areaInformasi = Kotak("AreaInformasi", canvasObject.transform,
                new Vector2(0f, BatasBawahHeaderCadangan), Vector2.one,
                new Color32(194,222,240,255), false).rectTransform;

            BuatHUD(Mathf.Clamp(jumlahNyawa, 1, 15));
            BuatKartuSoal();
            BuatJawaban("JawabanKiri", new Vector2(.025f, .31f), new Vector2(.30f, .58f),
                new Rect(0, 0, .5f, 1), out jawabanKiri);
            BuatJawaban("JawabanKanan", new Vector2(.70f, .31f), new Vector2(.975f, .58f),
                new Rect(.5f, 0, .5f, 1), out jawabanKanan);
            var barInfo = Kotak("Petunjuk", game, new Vector2(.17f,.02f), new Vector2(.83f,.095f),
                new Color(.07f,.24f,.40f,.88f));
            info = Teks("Info", barInfo.rectTransform, "", new Vector2(.02f,.03f), new Vector2(.98f,.97f), 30, Color.white);

            countdown = Teks("Countdown", viewport, "", new Vector2(.38f,.35f), new Vector2(.62f,.65f), 132, Color.white);
            var outline = countdown.gameObject.AddComponent<Outline>();
            outline.effectColor = warnaTerpilih;
            outline.effectDistance = new Vector2(3,-3);
            countdown.gameObject.SetActive(false);

            BuatPause();
            TampilkanGameplay(false);
            sudahDibuat = true;
            Canvas.ForceUpdateCanvases();
            SesuaikanArea();
            return true;
        }

        private void BuatHUD(int jumlahNyawa)
        {
            // Seluruh HUD berada di dalam area informasi.
            var p = Tombol("Pause", areaInformasi, new Vector2(.055f,.24f), new Vector2(.125f,.76f),
                warnaBiruInformasi, "", 40, () => pauseAction?.Invoke());
            // Dua batang untuk ikon pause; tidak bergantung pada glyph font.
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
            // Kartu soal selalu di tengah (anchor X simetris) dengan tinggi tetap.
            var panel = Kotak("KartuSoal", areaInformasi, new Vector2(.185f,.08f),
                new Vector2(.815f,.82f), Color.white);
            panel.pixelsPerUnitMultiplier = .70f;
            kartuSoal = panel.rectTransform;

            // Kapsul nomor soal menonjol di atas kartu putih seperti referensi.
            var badge = Kotak("BadgeSoal", kartuSoal, new Vector2(.34f,.875f), new Vector2(.66f,1.23f), warnaBiruInformasi);
            badge.pixelsPerUnitMultiplier = .50f;
            progres = Teks("NomorSoal", badge.rectTransform, "", new Vector2(.04f,.05f), new Vector2(.96f,.95f), 34, Color.white);
            pertanyaan = Teks("Pertanyaan", kartuSoal, "", new Vector2(.035f,.045f), new Vector2(.965f,.84f), 50, warnaTeksInformasi);
            gambarSoal = Kotak("GambarSoal", kartuSoal, new Vector2(.38f,.44f), new Vector2(.62f,.84f), Color.white, false);
            gambarSoal.preserveAspect = true;
            gambarSoal.gameObject.SetActive(false);
        }

        private void BuatJawaban(string nama, Vector2 min, Vector2 max, Rect uv, out TextMeshProUGUI label)
        {
            RectTransform holder = Panel(nama, game, min, max);
            var o = new GameObject("Model3D", typeof(RectTransform), typeof(RawImage));
            o.transform.SetParent(holder, false);
            var raw = o.GetComponent<RawImage>();
            Tempat(raw.rectTransform, Vector2.zero, Vector2.one);
            raw.texture = stage.Texture;
            raw.uvRect = uv;
            raw.raycastTarget = false;
            // Teks di atas render mesh asli, bukan di atas PNG bubble.
            label = Teks("LabelJawaban", holder, "", new Vector2(.10f,.15f), new Vector2(.90f,.85f), 47, Color.black);
            label.fontStyle |= FontStyles.Bold;
        }

        private void BuatPause()
        {
            menuRoot = Panel("MenuOverlay", viewport, Vector2.zero, Vector2.one);
            Kotak("LatarGelap", menuRoot, Vector2.zero, Vector2.one, new Color(0,0,0,.58f), false).raycastTarget = true;
            menuPause = Kotak("MenuPause", menuRoot, new Vector2(.27f,.22f), new Vector2(.73f,.80f), Color.white).rectTransform;
            Teks("Judul", menuPause, "Permainan Dijeda", new Vector2(.05f,.73f), new Vector2(.95f,.94f), 52, warnaTeks);
            Tombol("Lanjut", menuPause, new Vector2(.14f,.52f), new Vector2(.86f,.69f), warnaTerpilih,
                "Lanjutkan", 40, () => lanjutAction?.Invoke());
            Tombol("Ulang", menuPause, new Vector2(.14f,.31f), new Vector2(.86f,.48f), warnaTerpilih,
                "Ulangi Permainan", 40, () =>
                {
                    menuPause.gameObject.SetActive(false);
                    menuKonfirmasi.gameObject.SetActive(true);
                });
            Tombol("Kembali", menuPause, new Vector2(.14f,.1f), new Vector2(.86f,.27f), warnaTerpilih,
                "Kembali ke Menu", 40, () => menuAction?.Invoke());

            menuKonfirmasi = Kotak("KonfirmasiUlang", menuRoot, new Vector2(.27f,.30f), new Vector2(.73f,.70f), Color.white).rectTransform;
            Teks("Judul", menuKonfirmasi, "Ulangi permainan dari awal?", new Vector2(.07f,.48f), new Vector2(.93f,.92f), 43, warnaTeks);
            Tombol("Batal", menuKonfirmasi, new Vector2(.07f,.12f), new Vector2(.48f,.4f), new Color32(135,145,155,255),
                "Batal", 38, () =>
                {
                    menuKonfirmasi.gameObject.SetActive(false);
                    menuPause.gameObject.SetActive(true);
                });
            Tombol("Ulangi", menuKonfirmasi, new Vector2(.52f,.12f), new Vector2(.93f,.4f), warnaTerpilih,
                "Ulangi", 38, () => ulangAction?.Invoke());
            menuRoot.gameObject.SetActive(false);
        }

        public void TampilkanGameplay(bool tampil)
        {
            game.gameObject.SetActive(tampil);
            areaInformasi.gameObject.SetActive(tampil);
        }

        public void TampilkanSoal(string teksSoal, Sprite gambar, int nomor, int total, string kiri, string kanan)
        {
            pertanyaan.text = teksSoal;
            progres.text = $"Soal {nomor}/{total}";
            jawabanKiri.text = kiri;
            jawabanKanan.text = kanan;
            adaGambar = gambar != null;
            tataLetakKotor = true;
            gambarSoal.sprite = gambar;
            gambarSoal.gameObject.SetActive(adaGambar);
            Tempat(pertanyaan.rectTransform, new Vector2(.035f,.045f),
                new Vector2(.965f, adaGambar ? .42f : .84f));
            SetPilihan(-1);
            SesuaikanArea();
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

        public void SetInfo(string teks) { info.text = teks; }

        public void SetCountdown(int angka)
        {
            countdown.gameObject.SetActive(angka > 0);
            countdown.text = angka > 0 ? angka.ToString() : "";
            countdown.transform.SetAsLastSibling();
        }

        public void SetPilihan(int sisi)
        {
            pilihan = sisi;
            stage.SetColors(sisi == 0 ? warnaTerpilih : warnaNetral,
                sisi == 1 ? warnaTerpilih : warnaNetral);
            jawabanKiri.color = sisi == 0 ? Color.white : Color.black;
            jawabanKanan.color = sisi == 1 ? Color.white : Color.black;
        }

        public void SetFeedback(bool benar, bool waktuHabis)
        {
            SetInfo(waktuHabis ? "Waktu habis!" : benar ? "Benar!" : "Belum tepat!");
            if (waktuHabis || pilihan < 0) return;
            Color feedback = benar ? warnaBenar : warnaSalah;
            stage.SetColors(pilihan == 0 ? feedback : warnaNetral, pilihan == 1 ? feedback : warnaNetral);
        }

        public void TampilkanPause(bool tampil)
        {
            menuRoot.gameObject.SetActive(tampil);
            menuPause.gameObject.SetActive(tampil);
            menuKonfirmasi.gameObject.SetActive(false);
            if (tampil) menuRoot.SetAsLastSibling();
        }

        public void TampilkanHasil(int benar, int total)
        {
            TampilkanGameplay(false);
            TampilkanPause(false);
            SetCountdown(0);
            var hasil = Kotak("Hasil", viewport, new Vector2(.25f,.27f), new Vector2(.75f,.75f), Color.white);
            Teks("Judul", hasil.rectTransform, "Permainan Selesai", new Vector2(.06f,.67f),
                new Vector2(.94f,.94f), 54, warnaTeks);
            Teks("HasilJawaban", hasil.rectTransform, $"Jawaban benar: {benar}/{total}", new Vector2(.06f,.35f),
                new Vector2(.94f,.66f), 52, warnaTeks);
            Tombol("Kembali", hasil.rectTransform, new Vector2(.14f,.09f), new Vector2(.86f,.29f), warnaTerpilih,
                "Kembali ke Menu", 40, () => menuAction?.Invoke());
        }

        private void LateUpdate()
        {
            if (!sudahDibuat) return;
            SesuaikanArea();
            stage.KeepTexture();
        }

        private void SesuaikanArea()
        {
            if (areaWebcam == null || Screen.width < 2 || Screen.height < 2) return;

            // Annotatable Screen berada di bawah Body. Gunakan sisi atas Body
            // sebagai pemisah, bukan sisi atas gambar webcam yang mungkin letterbox.
            float batasHeader = BatasBawahHeaderCadangan;
            var body = areaWebcam.parent as RectTransform;
            if (body != null)
            {
                Rect areaBody = ScreenRect(body);
                float batasBody = areaBody.yMax / Screen.height;
                if (areaBody.width > 2f && areaBody.height > 2f &&
                    batasBody > .1f && batasBody < .98f)
                    batasHeader = batasBody;
            }

            Vector2 minHeader = new Vector2(0f, batasHeader);
            if (areaInformasi.anchorMin != minHeader ||
                areaInformasi.anchorMax != Vector2.one)
                Tempat(areaInformasi, minHeader, Vector2.one);

            Rect kamera = ScreenRect(areaWebcam);
            if (kamera.width < 2 || kamera.height < 2) return;

            if (sesuaikanRasioKamera)
            {
                float aspect = rasioKameraCadangan;
                var raw = areaWebcam.GetComponent<RawImage>();
                if (raw != null && raw.texture != null && raw.texture.height > 0)
                {
                    float width = raw.texture.width * Mathf.Abs(raw.uvRect.width);
                    float height = raw.texture.height * Mathf.Abs(raw.uvRect.height);
                    if (height > 0 && width > 0)
                    {
                        aspect = width / height;
                        // Pilih orientasi yang sejalan dengan frame tampilan.
                        if ((aspect < 1f) != (kamera.width < kamera.height)) aspect = 1f / aspect;
                    }
                }
                aspect = Mathf.Max(.1f, aspect);
                if (kamera.width / kamera.height > aspect)
                {
                    float w = kamera.height * aspect;
                    kamera.x += (kamera.width - w) * .5f;
                    kamera.width = w;
                }
                else
                {
                    float h = kamera.width / aspect;
                    kamera.y += (kamera.height - h) * .5f;
                    kamera.height = h;
                }
            }

            Rect screen = new Rect(0,0,Screen.width,Screen.height);
            // Bubble dan petunjuk tetap menggunakan viewport kamera asli,
            // namun tidak dapat keluar ke bagian informasi di atas.
            Rect areaBermain = new Rect(0f, 0f, Screen.width, Screen.height * batasHeader);
            Rect safe = Intersection(Intersection(Intersection(kamera, Screen.safeArea), screen), areaBermain);
            if (safe.width < 2 || safe.height < 2) return;
            float mx = safe.width * marginHorizontal, my = safe.height * marginVertikal;
            Rect baru = Rect.MinMaxRect(safe.xMin + mx, safe.yMin + my, safe.xMax - mx, safe.yMax - my);
            Vector2 min = new Vector2(baru.xMin / Screen.width, baru.yMin / Screen.height);
            Vector2 max = new Vector2(baru.xMax / Screen.width, baru.yMax / Screen.height);
            if (baru != viewportPixels || viewport.anchorMin != min || viewport.anchorMax != max)
            {
                viewportPixels = baru;
                Tempat(viewport,min,max);
                tataLetakKotor = true;
            }
            Rect kotak = kotakCek != null && kotakCek.gameObject.activeInHierarchy
                ? ScreenRect(kotakCek) : new Rect(0,0,0,0);
            if (tataLetakKotor || kotak != kotakTerakhir)
            {
                kotakTerakhir = kotak;
                tataLetakKotor = false;
                AturKartuSoal(kotak);
            }
        }

        private void AturKartuSoal(Rect kotak)
        {
            Tempat(kartuSoal, new Vector2(.185f,.08f), new Vector2(.815f,.82f));
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (canvas.worldCamera != null ? canvas.worldCamera : Camera.main) : null;
            rect.GetWorldCorners(cornersBuffer);
            Vector2 min = new Vector2(float.MaxValue,float.MaxValue);
            Vector2 max = new Vector2(float.MinValue,float.MinValue);
            foreach (var corner in cornersBuffer)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam,corner);
                min = Vector2.Min(min,p);
                max = Vector2.Max(max,p);
            }
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }

        private static Rect Intersection(Rect a, Rect b)
        {
            float x = Mathf.Max(a.xMin,b.xMin), y = Mathf.Max(a.yMin,b.yMin);
            return new Rect(x,y,Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-x),
                Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-y));
        }

        private static float OverlapArea(Rect a, Rect b)
        {
            Rect r = Intersection(a,b);
            return r.width*r.height;
        }

        private static Mesh CariMeshBubble(GameObject model)
        {
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            foreach (var f in filters)
            {
                if (f.sharedMesh == null) continue;
                if (f.name.IndexOf("BubbleSquare", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    f.sharedMesh.name.IndexOf("BubbleSquare", StringComparison.OrdinalIgnoreCase) >= 0)
                    return f.sharedMesh;
            }
            // Jangan mengambil Cube tambahan jika FBX berisi beberapa mesh.
            if (filters.Length == 1) return filters[0].sharedMesh;
            return null;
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

        private void OnDestroy()
        {
            if (stage != null) stage.Dispose();
            if (canvasObject != null) Destroy(canvasObject);
            if (heartSprite != null) Destroy(heartSprite);
            if (heartTexture != null) Destroy(heartTexture);
            if (roundedSprite != null) Destroy(roundedSprite);
            if (roundedTexture != null) Destroy(roundedTexture);
        }

        // Satu kamera RenderTexture untuk dua objek MESH 3D asli dari FBX.
        // Hanya dirender kembali saat warna berubah untuk mengurangi beban TV.
        private sealed class BubbleStage : IDisposable
        {
            private const int Layer = 31;
            private GameObject root;
            private Camera cam;
            private Material materialKiri, materialKanan;
            private Color kiri, kanan;
            private bool warnaSudahDiatur;
            public RenderTexture Texture { get; private set; }

            public BubbleStage(Mesh mesh, Material sumber, Color neutral)
            {
                root = new GameObject("Bubble3DStage");
                root.transform.position = new Vector3(10000,10000,10000);

                Texture = new RenderTexture(768,384,24,RenderTextureFormat.ARGB32);
                Texture.name = "MoveAndJumpBubble3D";
                Texture.useMipMap = false;
                Texture.antiAliasing = 1;
                Texture.Create();

                var cameraObject = new GameObject("BubbleCamera", typeof(Camera));
                cameraObject.transform.SetParent(root.transform,false);
                cameraObject.transform.localPosition = new Vector3(0,0,-6);
                cam = cameraObject.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 1.15f;
                cam.aspect = 2f;
                cam.nearClipPlane = .1f;
                cam.farClipPlane = 18f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.cullingMask = 1 << Layer;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.depth = -100;
                cam.targetTexture = Texture;

                materialKiri = BuatMaterial(sumber);
                materialKanan = BuatMaterial(sumber);
                BuatMesh(mesh,materialKiri,-1.15f,"BubbleKiri3D");
                BuatMesh(mesh,materialKanan,1.15f,"BubbleKanan3D");
                Cahaya("Key",new Vector3(-2.5f,3,-3.5f),4.5f);
                Cahaya("Fill",new Vector3(2.5f,-1,-3),2.5f);

                RenderPipelineManager.endCameraRendering += RenderSelesai;
                Camera.onPostRender += RenderSelesaiBuiltIn;
                SetColors(neutral,neutral);
            }

            private static Material BuatMaterial(Material sumber)
            {
                if (sumber != null) return new Material(sumber);
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader == null) throw new InvalidOperationException("Shader bubble 3D tidak tersedia.");
                var m = new Material(shader);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",.55f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",0f);
                return m;
            }

            private void BuatMesh(Mesh mesh, Material material, float x, string nama)
            {
                var o = new GameObject(nama, typeof(MeshFilter), typeof(MeshRenderer));
                o.layer = Layer;
                o.transform.SetParent(root.transform,false);
                o.GetComponent<MeshFilter>().sharedMesh = mesh;
                o.GetComponent<MeshRenderer>().sharedMaterial = material;
                var b = mesh.bounds;
                Vector3 s = b.size;
                Quaternion rot = Quaternion.identity;
                if (s.y <= s.x && s.y <= s.z) rot = Quaternion.Euler(90,0,0);
                else if (s.x <= s.y && s.x <= s.z) rot = Quaternion.Euler(0,90,0);
                float scale = 1.95f / Mathf.Max(.001f, Mathf.Max(s.x, Mathf.Max(s.y,s.z)));
                o.transform.localRotation = rot;
                o.transform.localScale = Vector3.one * scale;
                o.transform.localPosition = new Vector3(x,0,0) - rot*(b.center*scale);
            }

            private void Cahaya(string nama, Vector3 posisi,float power)
            {
                var o = new GameObject(nama,typeof(Light));
                o.transform.SetParent(root.transform,false);
                o.transform.localPosition = posisi;
                var l = o.GetComponent<Light>();
                l.type = LightType.Point;
                l.range = 12f;
                l.intensity = power;
                l.cullingMask = 1 << Layer;
                l.shadows = LightShadows.None;
            }

            public void SetColors(Color left, Color right)
            {
                if (warnaSudahDiatur && kiri == left && kanan == right) return;
                kiri = left; kanan = right; warnaSudahDiatur = true;
                SetColor(materialKiri,left);
                SetColor(materialKanan,right);
                cam.enabled = true;
            }

            private static void SetColor(Material m, Color c)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",c);
                if (m.HasProperty("_Color")) m.SetColor("_Color",c);
            }

            public void KeepTexture()
            {
                if (!Texture.IsCreated())
                {
                    Texture.Create();
                    cam.enabled = true;
                }
            }

            private void RenderSelesai(ScriptableRenderContext ctx, Camera rendered)
            {
                if (rendered == cam) cam.enabled = false;
            }

            private void RenderSelesaiBuiltIn(Camera rendered)
            {
                if (rendered == cam) cam.enabled = false;
            }

            public void Dispose()
            {
                RenderPipelineManager.endCameraRendering -= RenderSelesai;
                Camera.onPostRender -= RenderSelesaiBuiltIn;
                if (cam != null) cam.targetTexture = null;
                if (Texture != null) { Texture.Release(); UnityEngine.Object.Destroy(Texture); }
                if (materialKiri != null) UnityEngine.Object.Destroy(materialKiri);
                if (materialKanan != null) UnityEngine.Object.Destroy(materialKanan);
                if (root != null) UnityEngine.Object.Destroy(root);
            }
        }
    }
}
