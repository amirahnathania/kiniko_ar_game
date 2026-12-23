using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject modePanel;
        [SerializeField] private string bubbleGrabScene = "BubbleGrab";
        [SerializeField] private string moveAndJumpScene = "MoveAndJump";

        private GameObject popup;
        private GameObject popupBubbleGrab;
        private GameObject panggungMoveAndJump;
        private GameObject panggungBubbleGrab;
        private Sprite bulat;

        public void Setup(GameObject start, GameObject mode)
        {
            startPanel = start;
            modePanel = mode;
        }

        // Menandai saat MainMenu dibuka dari tombol Batal kalibrasi.
        private static bool kembaliKeModeSelect;

        private void Awake()
        {
            if (kembaliKeModeSelect)
            {
                kembaliKeModeSelect = false;
                ShowModeSelect();
            }
            else
            {
                ShowStart();
            }
        }

        public static void ReturnToModeSelect()
        {
            if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Debug.LogError("Scene 'MainMenu' belum ada di Build Settings.");
                return;
            }

            kembaliKeModeSelect = true;
            SceneManager.LoadScene("MainMenu");
        }

        public void ShowStart() => SetPanel(true);
        public void ShowModeSelect() => SetPanel(false);

        public void PlayBubbleGrab()
        {
            if (popupBubbleGrab == null)
                BuatPopupBubbleGrab();

            popupBubbleGrab.SetActive(true);
            panggungBubbleGrab.SetActive(true);
        }

        public void PlayMoveAndJump()
        {
            if (popup == null) BuatPopup();
            popup.SetActive(true);
            panggungMoveAndJump.SetActive(true);
        }

        private void SetPanel(bool start)
        {
            startPanel.SetActive(start);
            modePanel.SetActive(!start);
        }

        private void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogError($"Scene '{sceneName}' belum ada di Build Settings.");
        }

        // ==================================================
        // POPUP CARA BERMAIN MOVE AND JUMP
        // Kode asli dipertahankan
        // ==================================================

        private void BuatPopup()
        {
            bulat = BuatSpriteBulat();

            var gelap = Kotak("PopupCaraBermain", transform, Vector2.zero, Vector2.zero,
                new Color(0.1f, 0.07f, 0.25f, 0.7f), false);
            gelap.rectTransform.anchorMin = Vector2.zero;
            gelap.rectTransform.anchorMax = Vector2.one;
            popup = gelap.gameObject;

            var kartu = Kotak("Kartu", popup.transform, Vector2.zero,
                new Vector2(1300, 920), Color.white).transform;

            var layar = ((RectTransform)transform).rect;

            kartu.localScale = Vector3.one *
                Mathf.Min(1f, layar.height * 0.95f / 920f,
                layar.width * 0.95f / 1300f);

            Teks(kartu, "Cara Bermain Move and Jump", 70, Warna("#3B2A78"),
                new Vector2(0, 375), new Vector2(1200, 100));

            // Kelompok panggung Move and Jump, agar kamera dan lampu
            // bisa dinonaktifkan saat popup ditutup.
            panggungMoveAndJump = new GameObject("PanggungTutorialMoveAndJump");

            // lampu untuk karakter 3D
            var lampu = new GameObject("LampuKarakter", typeof(Light));
            lampu.transform.SetParent(panggungMoveAndJump.transform, false);
            lampu.GetComponent<Light>().type = LightType.Directional;
            lampu.transform.rotation = Quaternion.Euler(30, -20, 0);

            Langkah(kartu, -380, "#1887E0", "1. Geser ke\njawaban", 0);
            Langkah(kartu, 0, "#22B573", "2. Kembali\nke tengah", 1);
            Langkah(kartu, 380, "#8B45D6", "3. Lompat\nke kotak!", 2);

            Teks(kartu, "Geser ke kiri atau kanan untuk pilih jawaban,\n" +
                "kembali ke tengah, lalu lompat kena kotak!",
                46, Warna("#333333"),
                new Vector2(0, -178), new Vector2(1220, 150));

            var tombol = Kotak("Mengerti", kartu, new Vector2(0, -345),
                new Vector2(460, 130), Warna("#FF8A1F"));

            Teks(tombol.transform, "Mengerti", 58, Color.white,
                Vector2.zero, new Vector2(460, 130));

            tombol.gameObject.AddComponent<Button>()
                .onClick.AddListener(() => Load(moveAndJumpScene));

            tombol.gameObject.AddComponent<ButtonPop>();

            BuatTombolTutup(kartu, popup, panggungMoveAndJump);
        }

        // ==================================================
        // POPUP CARA BERMAIN BUBBLE GRAB
        // ==================================================

        private void BuatPopupBubbleGrab()
        {
            if (bulat == null)
                bulat = BuatSpriteBulat();

            var gelap = Kotak(
                "PopupCaraBermainBubbleGrab",
                transform,
                Vector2.zero,
                Vector2.zero,
                new Color(0.1f, 0.07f, 0.25f, 0.7f),
                false
            );

            gelap.rectTransform.anchorMin = Vector2.zero;
            gelap.rectTransform.anchorMax = Vector2.one;

            popupBubbleGrab = gelap.gameObject;

            var kartu = Kotak(
                "Kartu",
                popupBubbleGrab.transform,
                Vector2.zero,
                new Vector2(1300, 920),
                Color.white
            ).transform;

            var layar = ((RectTransform)transform).rect;

            kartu.localScale = Vector3.one *
                Mathf.Min(
                    1f,
                    layar.height * 0.95f / 920f,
                    layar.width * 0.95f / 1300f
                );

            Teks(
                kartu,
                "Cara Bermain Bubble Grab",
                70,
                Warna("#3B2A78"),
                new Vector2(0, 375),
                new Vector2(1200, 100)
            );

            // Kelompok panggung Bubble Grab.
            panggungBubbleGrab = new GameObject("PanggungTutorialBubbleGrab");

            // Lampu karakter Bubble Grab
            var lampu = new GameObject(
                "LampuKarakterBubbleGrab",
                typeof(Light)
            );

            lampu.transform.SetParent(panggungBubbleGrab.transform, false);
            lampu.GetComponent<Light>().type = LightType.Directional;
            lampu.transform.rotation = Quaternion.Euler(30, -20, 0);

            // Tiga tahapan Bubble Grab
            Langkah(
                kartu,
                -380,
                "#1887E0",
                "1. Angkat satu\ntangan",
                3
            );

            Langkah(
                kartu,
                0,
                "#22B573",
                "2. Arahkan ke\njawaban",
                4
            );

            Langkah(
                kartu,
                380,
                "#8B45D6",
                "3. Genggam\nbubble!",
                5
            );

            Teks(
                kartu,
                "Gunakan satu tangan untuk menggenggam\n" +
                "bubble yang berisi jawaban benar.",
                46,
                Warna("#333333"),
                new Vector2(0, -178),
                new Vector2(1220, 150)
            );

            var tombol = Kotak(
                "Mengerti",
                kartu,
                new Vector2(0, -345),
                new Vector2(460, 130),
                Warna("#FF8A1F")
            );

            Teks(
                tombol.transform,
                "Mengerti",
                58,
                Color.white,
                Vector2.zero,
                new Vector2(460, 130)
            );

            tombol.gameObject.AddComponent<Button>()
                .onClick.AddListener(() => Load(bubbleGrabScene));

            tombol.gameObject.AddComponent<ButtonPop>();

            BuatTombolTutup(kartu, popupBubbleGrab, panggungBubbleGrab);
        }

        // ==================================================
        // TOMBOL TUTUP POPUP UNTUK KEDUA PERMAINAN
        // ==================================================

        private void BuatTombolTutup(
            Transform kartu,
            GameObject popupAktif,
            GameObject panggungAktif)
        {
            var tombol = Kotak(
                "TombolTutup",
                kartu,
                new Vector2(650, 460),
                new Vector2(100, 100),
                Warna("#EF4444")
            );

            // Membuat background tombol berbentuk lingkaran utuh
            tombol.type = Image.Type.Simple;
            tombol.preserveAspect = true;

            Teks(
                tombol.transform,
                "×",
                85,
                Color.white,
                Vector2.zero,
                new Vector2(100, 100)
            );

            var button = tombol.gameObject.AddComponent<Button>();
            button.targetGraphic = tombol;

            button.onClick.AddListener(() =>
            {
                popupAktif.SetActive(false);

                if (panggungAktif != null)
                    panggungAktif.SetActive(false);

                ShowModeSelect();
            });
        }

        // ==================================================
        // TEMPLATE KARTU TUTORIAL
        // ==================================================

        private void Langkah(
            Transform induk,
            float x,
            string warna,
            string judul,
            int jenis)
        {
            var k = Kotak(
                "Langkah",
                induk,
                new Vector2(x, 90),
                new Vector2(350, 360),
                Warna(warna)
            ).transform;

            var layar3D = new GameObject(
                "Layar3D",
                typeof(RectTransform),
                typeof(RawImage)
            ).GetComponent<RawImage>();

            layar3D.transform.SetParent(k, false);
            layar3D.rectTransform.sizeDelta = new Vector2(283, 230);
            layar3D.rectTransform.anchoredPosition = new Vector2(0, -62);
            layar3D.texture = BuatPanggung(jenis, Warna(warna));

            Teks(
                k,
                judul,
                46,
                Color.white,
                new Vector2(0, 113),
                new Vector2(345, 125)
            );

            if (jenis == 0)
            {
                Teks(k, "<", 70, Color.white,
                    new Vector2(-145, -65), new Vector2(60, 90));

                Teks(k, ">", 70, Color.white,
                    new Vector2(145, -65), new Vector2(60, 90));
            }
        }

        // ==================================================
        // PANGGUNG DAN KARAKTER 3D
        // Digunakan oleh kedua permainan
        // ==================================================

        private RenderTexture BuatPanggung(int jenis, Color latar)
        {
            var panggung = new GameObject("Panggung3D").transform;

            var grupPanggung = jenis <= 2
                ? panggungMoveAndJump
                : panggungBubbleGrab;

            panggung.SetParent(grupPanggung.transform, false);
            panggung.position = new Vector3(1000 + jenis * 20, 0, 0);

            var hasil = new RenderTexture(640, 520, 24)
            {
                antiAliasing = 4
            };

            var kamera = new GameObject(
                "Kamera",
                typeof(Camera)
            ).GetComponent<Camera>();

            kamera.transform.SetParent(panggung, false);
            kamera.transform.localPosition = new Vector3(0, 1.35f, -10);
            kamera.orthographic = true;
            kamera.orthographicSize = 1.8f;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = latar;
            kamera.targetTexture = hasil;

            var orang = new GameObject("Orang").transform;
            orang.SetParent(panggung, false);

            Color kulit = Warna("#F2C09A");
            Color rambut = Warna("#3A2418");
            Color baju = Warna("#FF8A1F");
            Color celana = Warna("#24366B");
            Color gelap = Warna("#1E1412");

            // Badan
            Bentuk(
                PrimitiveType.Capsule,
                orang,
                new Vector3(0, 0.75f, 0),
                new Vector3(0.6f, 0.45f, 0.4f),
                baju
            );

            // Kepala
            Bentuk(
                PrimitiveType.Sphere,
                orang,
                new Vector3(0, 1.45f, 0),
                Vector3.one * 0.75f,
                kulit
            );

            // Rambut
            Bentuk(
                PrimitiveType.Sphere,
                orang,
                new Vector3(0, 1.56f, 0.1f),
                Vector3.one * 0.78f,
                rambut
            );

            // Wajah
            foreach (float sisi in new[] { -1f, 1f })
            {
                Bentuk(
                    PrimitiveType.Sphere,
                    orang,
                    new Vector3(sisi * 0.13f, 1.48f, -0.35f),
                    Vector3.one * 0.1f,
                    gelap
                );

                Bentuk(
                    PrimitiveType.Sphere,
                    orang,
                    new Vector3(sisi * 0.11f, 1.5f, -0.4f),
                    Vector3.one * 0.03f,
                    Color.white
                );

                Bentuk(
                    PrimitiveType.Sphere,
                    orang,
                    new Vector3(sisi * 0.23f, 1.37f, -0.28f),
                    new Vector3(0.1f, 0.07f, 0.05f),
                    Warna("#F08C8C")
                );
            }

            // Mulut
            Bentuk(
                PrimitiveType.Sphere,
                orang,
                new Vector3(0, 1.3f, -0.35f),
                new Vector3(0.18f, 0.07f, 0.05f),
                Warna("#B5363C")
            );

            // Khusus Bubble Grab
            if (jenis >= 3)
            {
                BuatTutorialBubbleGrab(
                    panggung,
                    orang,
                    jenis,
                    baju,
                    kulit,
                    celana,
                    gelap
                );

                return hasil;
            }

            // =============================================
            // ANIMASI ASLI MOVE AND JUMP
            // =============================================

            var gerak = orang.gameObject.AddComponent<AnimasiGerak>();

            gerak.jenis = jenis;

            gerak.tanganKiri = Anggota(
                orang,
                new Vector3(-0.3f, 1f, 0),
                new Vector3(-0.3f, -0.45f, 0),
                0.17f,
                baju,
                kulit
            );

            gerak.tanganKanan = Anggota(
                orang,
                new Vector3(0.3f, 1f, 0),
                new Vector3(0.3f, -0.45f, 0),
                0.17f,
                baju,
                kulit
            );

            Anggota(
                orang,
                new Vector3(-0.16f, 0.4f, 0),
                new Vector3(-0.05f, -0.68f, 0),
                0.21f,
                celana,
                gelap
            );

            Anggota(
                orang,
                new Vector3(0.16f, 0.4f, 0),
                new Vector3(0.05f, -0.68f, 0),
                0.21f,
                celana,
                gelap
            );

            if (jenis == 2)
            {
                var kotak = Bentuk(
                    PrimitiveType.Cube,
                    panggung,
                    new Vector3(0, 2.7f, 0),
                    Vector3.one * 0.48f,
                    Warna("#FFC928")
                );

                kotak.rotation =
                    Quaternion.Euler(-22, 0, 0) *
                    Quaternion.Euler(0, 40, 0);
            }

            return hasil;
        }

        // ==================================================
        // KARAKTER KHUSUS TUTORIAL BUBBLE GRAB
        // ==================================================

        private void BuatTutorialBubbleGrab(
            Transform panggung,
            Transform orang,
            int jenis,
            Color baju,
            Color kulit,
            Color celana,
            Color gelap)
        {
            // Tangan kiri
            var tanganKiri = Anggota(
                orang,
                new Vector3(-0.3f, 1f, 0),
                new Vector3(-0.3f, -0.45f, 0),
                0.17f,
                baju,
                kulit
            );

            // Tangan kanan
            var tanganKanan = Anggota(
                orang,
                new Vector3(0.3f, 1f, 0),
                new Vector3(0.3f, -0.45f, 0),
                0.17f,
                baju,
                kulit
            );

            // Kaki kiri
            Anggota(
                orang,
                new Vector3(-0.16f, 0.4f, 0),
                new Vector3(-0.05f, -0.68f, 0),
                0.21f,
                celana,
                gelap
            );

            // Kaki kanan
            Anggota(
                orang,
                new Vector3(0.16f, 0.4f, 0),
                new Vector3(0.05f, -0.68f, 0),
                0.21f,
                celana,
                gelap
            );

            // Telapak tangan
            Transform telapak = tanganKanan.GetChild(1);

            // Jari untuk gerakan membuka dan menggenggam
            Transform jari = BuatJari(tanganKanan, kulit);

            var gerak = orang.gameObject
                .AddComponent<AnimasiBubbleGrabTutorial>();

            gerak.jenis = jenis;
            gerak.tanganKiri = tanganKiri;
            gerak.tanganKanan = tanganKanan;
            gerak.telapak = telapak;
            gerak.jari = jari;

            // Tahap 2 dan 3 menggunakan bubble jawaban
            if (jenis == 4 || jenis == 5)
            {
                orang.localPosition = new Vector3(-0.4f, 0, 0);

                // Bubble jawaban yang benar
                gerak.bubbleTarget = BuatBubble(
                    panggung,
                    new Vector3(0.65f, 1.44f, 0.08f),
                    0.68f,
                    Warna("#FFD65A"),
                    "4"
                );

                // Bubble jawaban pilihan lainnya
                BuatBubble(
                    panggung,
                    new Vector3(1.4f, 2.25f, 0),
                    0.48f,
                    Warna("#BDEBFF"),
                    "2"
                );

                BuatBubble(
                    panggung,
                    new Vector3(1.45f, 0.65f, 0),
                    0.48f,
                    Warna("#FFB6DD"),
                    "6"
                );
            }

            // Efek bubble pecah pada tahap 3
            if (jenis == 5)
            {
                gerak.pecahan = new Transform[8];

                for (int i = 0; i < gerak.pecahan.Length; i++)
                {
                    var partikel = Bentuk(
                        PrimitiveType.Sphere,
                        panggung,
                        gerak.bubbleTarget.localPosition,
                        Vector3.one * 0.1f,
                        Warna("#FFE87A")
                    );

                    partikel.gameObject.SetActive(false);
                    gerak.pecahan[i] = partikel;
                }
            }
        }

        // ==================================================
        // MEMBUAT JARI TANGAN
        // ==================================================

        private static Transform BuatJari(
            Transform tangan,
            Color kulit)
        {
            var grupJari = new GameObject("JariTerbuka").transform;
            grupJari.SetParent(tangan, false);

            Vector3 ujung = new Vector3(0.3f, -0.45f, 0);
            Vector3 arah = ujung.normalized;

            Vector3 samping = new Vector3(
                -arah.y,
                arah.x,
                0
            ).normalized;

            float[] panjangJari = { 0.12f, 0.16f, 0.17f, 0.13f };

            // Empat jari
            for (int i = 0; i < 4; i++)
            {
                float panjang = panjangJari[i];
                float offset = (i - 1.5f) * 0.052f;

                Vector3 posisi =
                    ujung +
                    samping * offset +
                    arah * (0.075f + panjang / 2f);

                var jari = Bentuk(
                    PrimitiveType.Capsule,
                    grupJari,
                    posisi,
                    new Vector3(0.045f, panjang / 2f, 0.045f),
                    kulit
                );

                jari.localRotation =
                    Quaternion.FromToRotation(Vector3.up, arah);
            }

            // Ibu jari
            Vector3 arahIbu =
                (arah * 0.4f - samping * 0.8f).normalized;

            var ibuJari = Bentuk(
                PrimitiveType.Capsule,
                grupJari,
                ujung - samping * 0.09f + arahIbu * 0.035f,
                new Vector3(0.055f, 0.075f, 0.055f),
                kulit
            );

            ibuJari.localRotation =
                Quaternion.FromToRotation(Vector3.up, arahIbu);

            return grupJari;
        }

        // ==================================================
        // MEMBUAT BUBBLE 3D
        // ==================================================

        private static Transform BuatBubble(
            Transform induk,
            Vector3 posisi,
            float ukuran,
            Color warna,
            string jawaban)
        {
            var bubble = Bentuk(
                PrimitiveType.Sphere,
                induk,
                posisi,
                Vector3.one * ukuran,
                warna
            );

            bubble.name = "Bubble_" + jawaban;

            // Kilauan bubble
            Bentuk(
                PrimitiveType.Sphere,
                bubble,
                new Vector3(-0.22f, 0.25f, -0.36f),
                new Vector3(0.18f, 0.12f, 0.06f),
                Color.white
            );

            // Teks jawaban
            var objekTeks = new GameObject("Jawaban");
            objekTeks.transform.SetParent(bubble, false);

            var teks = objekTeks.AddComponent<TextMeshPro>();

            teks.text = jawaban;
            teks.fontSize = 5f;
            teks.fontStyle = FontStyles.Bold;
            teks.alignment = TextAlignmentOptions.Center;
            teks.color = Warna("#24366B");

            teks.rectTransform.sizeDelta = new Vector2(1f, 1f);
            teks.rectTransform.localPosition =
                new Vector3(0, -0.03f, -0.53f);

            return bubble;
        }

        // ==================================================
        // PEMBENTUK ANGGOTA TUBUH
        // ==================================================

        private static Transform Anggota(
            Transform induk,
            Vector3 pangkal,
            Vector3 arah,
            float tebal,
            Color warna,
            Color warnaUjung)
        {
            var sendi = new GameObject("Sendi").transform;

            sendi.SetParent(induk, false);
            sendi.localPosition = pangkal;

            var batang = Bentuk(
                PrimitiveType.Capsule,
                sendi,
                arah / 2f,
                new Vector3(
                    tebal,
                    arah.magnitude / 2f,
                    tebal
                ),
                warna
            );

            batang.localRotation =
                Quaternion.FromToRotation(Vector3.up, arah);

            Bentuk(
                PrimitiveType.Sphere,
                sendi,
                arah,
                Vector3.one * (tebal + 0.05f),
                warnaUjung
            );

            return sendi;
        }

        private static Transform Bentuk(
            PrimitiveType jenis,
            Transform induk,
            Vector3 pos,
            Vector3 ukuran,
            Color warna)
        {
            var go = GameObject.CreatePrimitive(jenis);

            Destroy(go.GetComponent<Collider>());

            go.transform.SetParent(induk, false);
            go.transform.localPosition = pos;
            go.transform.localScale = ukuran;

            go.GetComponent<Renderer>().material.color = warna;

            return go.transform;
        }

        // ==================================================
        // UI HELPER
        // ==================================================

        private Image Kotak(
            string nama,
            Transform induk,
            Vector2 pos,
            Vector2 ukuran,
            Color warna,
            bool sudutBulat = true)
        {
            var go = new GameObject(
                nama,
                typeof(RectTransform),
                typeof(Image)
            );

            go.transform.SetParent(induk, false);

            var img = go.GetComponent<Image>();
            img.color = warna;

            if (sudutBulat)
            {
                img.sprite = bulat;
                img.type = Image.Type.Sliced;
            }

            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = ukuran;

            return img;
        }

        private static void Teks(
            Transform induk,
            string isi,
            float besar,
            Color warna,
            Vector2 pos,
            Vector2 ukuran)
        {
            var go = new GameObject(
                "Teks",
                typeof(RectTransform)
            );

            go.transform.SetParent(induk, false);

            var t = go.AddComponent<TextMeshProUGUI>();

            t.text = isi;
            t.fontSize = besar;
            t.fontStyle = FontStyles.Bold;
            t.color = warna;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;

            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = ukuran;
        }

        private static Sprite BuatSpriteBulat()
        {
            const int r = 40;
            const int s = r * 2 + 2;

            var tex = new Texture2D(
                s,
                s,
                TextureFormat.RGBA32,
                false
            )
            {
                wrapMode = TextureWrapMode.Clamp
            };

            for (int x = 0; x < s; x++)
            {
                for (int y = 0; y < s; y++)
                {
                    float dx = Mathf.Max(
                        r - x,
                        x - (s - 1 - r),
                        0
                    );

                    float dy = Mathf.Max(
                        r - y,
                        y - (s - 1 - r),
                        0
                    );

                    float a = Mathf.Clamp01(
                        r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f
                    );

                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            }

            tex.Apply();

            return Sprite.Create(
                tex,
                new UnityEngine.Rect(0, 0, s, s),
                new Vector2(0.5f, 0.5f),
                100,
                0,
                SpriteMeshType.FullRect,
                new Vector4(r, r, r, r)
            );
        }

        private static Color Warna(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }

    // ======================================================
    // ANIMASI ASLI MOVE AND JUMP
    // TIDAK DIUBAH
    // ======================================================

    public class AnimasiGerak : MonoBehaviour
    {
        public int jenis; // 0 geser, 1 ke tengah, 2 lompat
        public Transform tanganKiri, tanganKanan;

        private void Update()
        {
            float t = Time.unscaledTime;
            float x = 0f, y = 0f, angkat = Mathf.Sin(t * 5f) * 15f;

            if (jenis == 0) x = Mathf.Sin(t * 2f) * 1.1f;
            else if (jenis == 1) x = Mathf.Lerp(-1.3f, 0f,
                Mathf.SmoothStep(0f, 1f,
                Mathf.Repeat(t * 0.6f, 1.4f)));
            else
            {
                float lompat = Mathf.Max(0f, Mathf.Sin(t * 4f));
                y = lompat * 0.45f;
                angkat = lompat * 100f; // tangan terangkat saat lompat
            }

            transform.localPosition = new Vector3(x, y, 0);
            tanganKiri.localRotation = Quaternion.Euler(0, 0, -angkat);
            tanganKanan.localRotation = Quaternion.Euler(0, 0, angkat);
        }
    }

    // ======================================================
    // ANIMASI KHUSUS BUBBLE GRAB
    // ======================================================

    public class AnimasiBubbleGrabTutorial : MonoBehaviour
    {
        // 3 = Angkat tangan
        // 4 = Arahkan ke jawaban
        // 5 = Genggam bubble

        public int jenis;

        public Transform tanganKiri;
        public Transform tanganKanan;
        public Transform telapak;
        public Transform jari;
        public Transform bubbleTarget;
        public Transform[] pecahan;

        private float waktuMulai;
        private Vector3 ukuranBubbleAwal;
        private Vector3 posisiBubbleAwal;
        private Vector3 ukuranTelapakAwal;

        private void Start()
        {
            waktuMulai = Time.unscaledTime;

            ukuranTelapakAwal = telapak.localScale;

            if (bubbleTarget != null)
            {
                ukuranBubbleAwal = bubbleTarget.localScale;
                posisiBubbleAwal = bubbleTarget.localPosition;
            }
        }

        private void Update()
        {
            float t = Mathf.Repeat(
                Time.unscaledTime - waktuMulai,
                3.4f
            );

            // Tangan kiri tetap di bawah
            tanganKiri.localRotation = Quaternion.identity;

            switch (jenis)
            {
                case 3:
                    AnimasiAngkatTangan(t);
                    break;

                case 4:
                    AnimasiArahkanTangan(t);
                    break;

                case 5:
                    AnimasiGenggamBubble(t);
                    break;
            }
        }

        // ==================================================
        // TAHAP 1: ANGKAT SATU TANGAN
        // ==================================================

        private void AnimasiAngkatTangan(float t)
        {
            float angkat =
                Halus(0f, 0.8f, t) *
                (1f - Halus(2.6f, 3.4f, t));

            float sudut = Mathf.Lerp(0f, 120f, angkat);

            tanganKanan.localRotation =
                Quaternion.Euler(0, 0, sudut);

            jari.gameObject.SetActive(true);
            telapak.localScale = ukuranTelapakAwal;
        }

        // ==================================================
        // TAHAP 2: ARAHKAN KE BUBBLE JAWABAN
        // ==================================================

        private void AnimasiArahkanTangan(float t)
        {
            float arah =
                Halus(0f, 1f, t) *
                (1f - Halus(2.6f, 3.4f, t));

            float sudut = Mathf.Lerp(35f, 100f, arah);

            tanganKanan.localRotation =
                Quaternion.Euler(0, 0, sudut);

            jari.gameObject.SetActive(true);
            telapak.localScale = ukuranTelapakAwal;

            if (bubbleTarget != null)
            {
                // Bubble berdenyut sebagai penanda jawaban
                float denyut =
                    1f + Mathf.Sin(t * 5f) * 0.06f;

                bubbleTarget.localScale =
                    ukuranBubbleAwal * denyut;
            }
        }

        // ==================================================
        // TAHAP 3: GENGGAM DAN PECAHKAN BUBBLE
        // ==================================================

        private void AnimasiGenggamBubble(float t)
        {
            float arah =
                Halus(0f, 0.9f, t) *
                (1f - Halus(2.6f, 3.4f, t));

            float sudut = Mathf.Lerp(35f, 100f, arah);

            tanganKanan.localRotation =
                Quaternion.Euler(0, 0, sudut);

            // Jari ditutup ketika tangan menggenggam
            bool menggenggam = t >= 1.15f && t < 2.25f;

            jari.gameObject.SetActive(!menggenggam);

            telapak.localScale = ukuranTelapakAwal *
                (menggenggam ? 1.15f : 1f);

            if (bubbleTarget != null)
            {
                // Bubble mengecil sebelum pecah
                float pecah = Halus(1.25f, 1.55f, t);

                bubbleTarget.localScale =
                    ukuranBubbleAwal *
                    Mathf.Max(0.001f, 1f - pecah);

                bubbleTarget.gameObject.SetActive(t < 1.55f);
            }

            // Partikel efek bubble pecah
            if (pecahan != null)
            {
                bool tampil = t >= 1.55f && t < 2.15f;

                float progres = Mathf.Clamp01(
                    (t - 1.55f) / 0.6f
                );

                for (int i = 0; i < pecahan.Length; i++)
                {
                    pecahan[i].gameObject.SetActive(tampil);

                    float sudutPartikel =
                        i * Mathf.PI * 2f / pecahan.Length;

                    Vector3 arahPartikel = new Vector3(
                        Mathf.Cos(sudutPartikel),
                        Mathf.Sin(sudutPartikel),
                        0
                    );

                    pecahan[i].localPosition =
                        posisiBubbleAwal +
                        arahPartikel * (0.15f + progres * 0.55f);

                    pecahan[i].localScale =
                        Vector3.one *
                        Mathf.Max(0.001f, 0.12f * (1f - progres));
                }
            }
        }

        private static float Halus(
            float mulai,
            float selesai,
            float waktu)
        {
            float nilai = Mathf.InverseLerp(
                mulai,
                selesai,
                waktu
            );

            return Mathf.SmoothStep(0f, 1f, nilai);
        }
    }
}