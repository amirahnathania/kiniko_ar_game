using Mediapipe.Tasks.Vision.PoseLandmarker;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // Prototype sementara. Pasang di GameObject DemoMoveAndJump.
    public class MoveAndJumpDemo : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private RectTransform kotakCek;
        [SerializeField] private Sprite bubbleJawaban;
        [SerializeField] private Sprite gambarHidung;
        [SerializeField] private TMP_FontAsset font;

        [Header("Pengujian")]
        [SerializeField] private bool ujiKeyboard = true;
        [SerializeField] private bool acakSoal = true;
        [SerializeField] private float waktuPerSoal = 60f;
        [SerializeField] private int nyawaAwal = 5;

        [Header("Deteksi Gerakan (nilai normalisasi layar)")]
        [SerializeField] private float batasGeser = 0.11f;
        [SerializeField] private float zonaTengah = 0.065f;
        [SerializeField] private float minimalKakiTerangkat = 0.025f;
        [SerializeField] private float toleransiKotak = 0.02f;

        [Header("Warna")]
        [SerializeField] private Color warnaTerpilih = new Color32(23, 121, 189, 255);
        [SerializeField] private Color warnaTeks = new Color32(44, 44, 53, 255);

        private enum State { BelumMulai, Countdown, Bermain, Feedback, Selesai }
        private State state = State.BelumMulai;
        private GameObject canvasObject, layarGame;
        private RectTransform root;
        private TextMeshProUGUI judulSoal, progres, timer, skor, info, teksTengah;
        private TextMeshProUGUI teksKiri, teksKanan;
        private Image gambarSoal, pilihanKiri, pilihanKanan;
        private Image[] hati;
        private Sprite heartSprite;
        private Texture2D heartTexture;
        private MoveAndJumpQuestion[] daftar;
        private int nomor, nyawa, benar, pilihan = -1, jawabanBenar;
        private float sisaWaktu, sisaTahap, posisiTengah, kakiAwal;
        private bool punyaKakiAwal, siapLompat;
        private int simulasiPosisi; // -1 = kiri, 0 = tengah, 1 = kanan
        private float abaikanPoseSampai;

        // Data ditulis dari callback MediaPipe (bisa berjalan di thread lain)
        // dan dibaca oleh Update pada main thread Unity.
        private struct PoseFrame
        {
            public bool valid;
            public float bodyX, headX, crownY, feetY, aspect;
            public long timestamp;
        }

        private static readonly object poseLock = new object();
        private static PoseFrame latest;

        // Tambahkan satu panggilan method ini di awal HeightCalibration.TerimaPose().
        public static void TerimaPoseDemo(PoseLandmarkerResult result,
            float cameraAspect, float hidungKePuncak, bool balikX)
        {
            PoseFrame frame = new PoseFrame
            {
                timestamp = System.Diagnostics.Stopwatch.GetTimestamp()
            };

            if (result.poseLandmarks == null || result.poseLandmarks.Count == 0 ||
                result.poseWorldLandmarks == null || result.poseWorldLandmarks.Count == 0)
            {
                SimpanPose(frame);
                return;
            }

            var img = result.poseLandmarks[0].landmarks;
            var world = result.poseWorldLandmarks[0].landmarks;
            if (img == null || world == null || img.Count < 29 || world.Count < 29)
            {
                SimpanPose(frame);
                return;
            }

            int[] titik = { 0, 11, 12, 23, 24, 27, 28 };
            foreach (int i in titik)
            {
                if ((img[i].visibility ?? 0f) < 0.5f ||
                    img[i].x < 0f || img[i].x > 1f ||
                    img[i].y < 0f || img[i].y > 1f)
                {
                    SimpanPose(frame);
                    return;
                }
            }

            float bahuLayar = new Vector2(
                (img[11].x - img[12].x) * cameraAspect,
                img[11].y - img[12].y).magnitude;
            float bahuMeter = new Vector2(
                world[11].x - world[12].x, world[11].y - world[12].y).magnitude;

            if (bahuMeter < 0.1f)
            {
                SimpanPose(frame);
                return;
            }

            float x = (img[11].x + img[12].x + img[23].x + img[24].x) / 4f;
            frame.valid = true;
            frame.bodyX = balikX ? 1f - x : x;
            frame.headX = balikX ? 1f - img[0].x : img[0].x;
            frame.crownY = img[0].y - hidungKePuncak * bahuLayar / bahuMeter;
            frame.feetY = (img[27].y + img[28].y) / 2f;
            frame.aspect = cameraAspect;
            SimpanPose(frame);
        }

        private static void SimpanPose(PoseFrame frame)
        {
            lock (poseLock) latest = frame;
        }

        private static bool AmbilPose(out PoseFrame frame)
        {
            lock (poseLock) frame = latest;
            double umur = (System.Diagnostics.Stopwatch.GetTimestamp() - frame.timestamp) /
                (double)System.Diagnostics.Stopwatch.Frequency;
            return frame.valid && umur <= 0.5;
        }

        // Hubungkan method ini ke On Mulai Bermain pada CalibrationButton.
        public void MulaiDemo()
        {
            if (state != State.BelumMulai) return;
            if (kotakCek == null)
            {
                Debug.LogError("Demo Move & Jump: isi referensi Kotak Cek di Inspector.");
                return;
            }

            daftar = MoveAndJumpDemoQuestions.BuatSoal(gambarHidung);
            if (acakSoal)
            {
                for (int i = daftar.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    var sementara = daftar[i];
                    daftar[i] = daftar[j];
                    daftar[j] = sementara;
                }
            }

            nomor = benar = 0;
            nyawa = Mathf.Max(1, nyawaAwal);
            posisiTengah = kotakCek.anchorMin.x;
            punyaKakiAwal = AmbilPose(out PoseFrame awal);
            if (punyaKakiAwal) kakiAwal = awal.feetY;

            BuatUI();
            layarGame.SetActive(false);
            sisaTahap = 3f;
            teksTengah.text = "3";
            teksTengah.gameObject.SetActive(true);
            state = State.Countdown;
        }

        private void Update()
        {
            if (state == State.Countdown)
            {
                sisaTahap -= Time.unscaledDeltaTime;
                teksTengah.text = Mathf.Max(1, Mathf.CeilToInt(sisaTahap)).ToString();
                if (sisaTahap <= 0f)
                {
                    if (AmbilPose(out PoseFrame awal))
                    {
                        kakiAwal = awal.feetY;
                        punyaKakiAwal = true;
                    }
                    teksTengah.gameObject.SetActive(false);
                    layarGame.SetActive(true);
                    TampilkanSoal();
                }
                return;
            }

            if (state == State.Feedback)
            {
                sisaTahap -= Time.unscaledDeltaTime;
                if (sisaTahap <= 0f)
                {
                    nomor++;
                    if (nyawa <= 0 || nomor >= daftar.Length) Akhiri();
                    else TampilkanSoal();
                }
                return;
            }

            if (state != State.Bermain) return;

            sisaWaktu -= Time.unscaledDeltaTime;
            TampilkanTimer();
            if (sisaWaktu <= 0f)
            {
                NilaiJawaban(true);
                return;
            }

            if (ujiKeyboard && ProsesKeyboard()) return;
            if (Time.unscaledTime < abaikanPoseSampai) return;

            if (AmbilPose(out PoseFrame pose)) ProsesPose(pose);
            else
            {
                siapLompat = false;
                info.text = "Berdiri di area kamera agar seluruh tubuh terlihat.";
            }
        }

        private void TampilkanSoal()
        {
            state = State.Bermain;
            pilihan = -1;
            siapLompat = false;
            sisaWaktu = Mathf.Max(1f, waktuPerSoal);
            simulasiPosisi = 0;

            var q = daftar[nomor];
            bool tukar = Random.Range(0, 2) == 1;
            teksKiri.text = tukar ? q.Jawaban2 : q.Jawaban1;
            teksKanan.text = tukar ? q.Jawaban1 : q.Jawaban2;
            jawabanBenar = tukar ? 1 - q.IndeksBenar : q.IndeksBenar;
            judulSoal.text = q.Pertanyaan;
            gambarSoal.sprite = q.Gambar;
            gambarSoal.gameObject.SetActive(q.Gambar != null);
            RectTransform rt = judulSoal.rectTransform;
            Tempat(rt, new Vector2(0.08f, 0.04f),
                new Vector2(0.92f, q.Gambar == null ? 0.96f : 0.40f));

            progres.text = $"Soal {nomor + 1}/{daftar.Length}";
            UpdateSkor();
            TampilkanTimer();
            UpdatePilihan();
            info.text = "Geser ke kiri atau kanan untuk memilih jawaban.";
        }

        private void ProsesPose(PoseFrame pose)
        {
            var induk = kotakCek.parent as RectTransform;
            if (induk == null || induk.rect.width <= 0f) return;
            // Sama dengan konversi koordinat pada HeightCalibration.
            float faktor = induk.rect.height * pose.aspect / induk.rect.width;
            float bodyX = 0.5f + (pose.bodyX - 0.5f) * faktor;
            float headX = 0.5f + (pose.headX - 0.5f) * faktor;
            float headY = 1f - pose.crownY;
            float geser = bodyX - posisiTengah;

            if (geser <= -batasGeser)
            {
                Pilih(0);
                siapLompat = false;
                return;
            }
            if (geser >= batasGeser)
            {
                Pilih(1);
                siapLompat = false;
                return;
            }

            bool tengah = Mathf.Abs(geser) <= zonaTengah;
            if (!tengah)
            {
                siapLompat = false;
                return;
            }
            if (!punyaKakiAwal)
            {
                kakiAwal = pose.feetY;
                punyaKakiAwal = true;
            }
            if (pilihan < 0)
            {
                info.text = "Geser ke kiri atau kanan untuk memilih jawaban.";
                return;
            }

            info.text = "Pilihan tersimpan. Kembali ke tengah lalu lompat ringan ke Kotak Cek.";
            float batasY = kotakCek.anchorMin.y;
            // Harus kembali ke bawah kotak dahulu, tidak menghitung kontak terus-menerus.
            if (headY < batasY - Mathf.Max(0.035f, toleransiKotak) &&
                Mathf.Abs(kakiAwal - pose.feetY) < minimalKakiTerangkat)
                siapLompat = true;

            float lebarKotak = Mathf.Max(0.045f, kotakCek.rect.width / induk.rect.width / 2f);
            bool kena = headY >= batasY - toleransiKotak &&
                Mathf.Abs(headX - posisiTengah) <= lebarKotak;
            bool kakiNaik = kakiAwal - pose.feetY >= minimalKakiTerangkat;
            if (siapLompat && kena && kakiNaik)
            {
                siapLompat = false;
                NilaiJawaban(false);
            }
        }

        private void Pilih(int sisi)
        {
            if (state != State.Bermain) return;
            if (pilihan != sisi)
            {
                pilihan = sisi;
                UpdatePilihan();
            }
            info.text = "Kembali ke tengah, lalu konfirmasi pada Kotak Cek.";
        }

        private void UpdatePilihan()
        {
            pilihanKiri.color = pilihan == 0 ? warnaTerpilih : Color.white;
            pilihanKanan.color = pilihan == 1 ? warnaTerpilih : Color.white;
            teksKiri.color = pilihan == 0 ? Color.white : warnaTeks;
            teksKanan.color = pilihan == 1 ? Color.white : warnaTeks;
        }

        private bool ProsesKeyboard()
        {
            bool kiri = false, kanan = false, tengah = false, cek = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            kiri |= Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            kanan |= Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            tengah |= Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            cek |= Input.GetKeyDown(KeyCode.Space);
#endif
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null)
            {
                kiri |= k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame;
                kanan |= k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame;
                tengah |= k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame;
                cek |= k.spaceKey.wasPressedThisFrame;
            }
#endif
            if (!kiri && !kanan && !tengah && !cek) return false;
            // Selama pengujian keyboard, pose kamera tidak langsung menimpa pilihan.
            abaikanPoseSampai = Time.unscaledTime + 3f;
            if (kiri) { simulasiPosisi = -1; Pilih(0); }
            if (kanan) { simulasiPosisi = 1; Pilih(1); }
            if (tengah)
            {
                simulasiPosisi = 0;
                info.text = "Di tengah. Tekan Space untuk simulasi konfirmasi.";
            }
            if (cek && simulasiPosisi == 0 && pilihan >= 0) NilaiJawaban(false);
            return true;
        }

        private void NilaiJawaban(bool waktuHabis)
        {
            if (state != State.Bermain) return;
            state = State.Feedback;
            sisaTahap = 1.1f;
            bool betul = !waktuHabis && pilihan == jawabanBenar;
            if (betul) benar++;
            else nyawa--;
            UpdateSkor();
            info.text = waktuHabis ? "Waktu habis!" : betul ? "Benar!" : "Belum tepat!";
            if (betul && pilihan == 0) pilihanKiri.color = new Color32(44, 168, 103, 255);
            if (betul && pilihan == 1) pilihanKanan.color = new Color32(44, 168, 103, 255);
            // Tidak menampilkan jawaban benar ketika salah.
            if (!betul && !waktuHabis && pilihan == 0) pilihanKiri.color = new Color32(203, 63, 69, 255);
            if (!betul && !waktuHabis && pilihan == 1) pilihanKanan.color = new Color32(203, 63, 69, 255);
        }

        private void UpdateSkor()
        {
            skor.text = $"Skor: {benar}/{daftar.Length}";
            for (int i = 0; i < hati.Length; i++)
                hati[i].color = i < nyawa ? new Color32(228, 64, 89, 255) : new Color32(145, 145, 150, 255);
        }

        private void TampilkanTimer()
        {
            int detik = Mathf.Max(0, Mathf.CeilToInt(sisaWaktu));
            timer.text = $"{detik / 60:00}:{detik % 60:00}";
        }

        private void Akhiri()
        {
            state = State.Selesai;
            layarGame.SetActive(false);
            kotakCek.gameObject.SetActive(false);
            Image card = Kotak("HasilDemo", root, new Vector2(.25f,.28f), new Vector2(.75f,.74f), Color.white);
            Teks("JudulHasil", card.rectTransform, "Permainan Selesai", new Vector2(.05f,.65f),
                new Vector2(.95f,.95f), 60, warnaTeks);
            Teks("SkorHasil", card.rectTransform, $"Skor: {benar}/{daftar.Length}", new Vector2(.05f,.35f),
                new Vector2(.95f,.65f), 65, warnaTeks);
            var kembali = Kotak("Kembali", card.rectTransform, new Vector2(.2f,.08f), new Vector2(.8f,.3f), warnaTerpilih);
            Button b = kembali.gameObject.AddComponent<Button>();
            b.targetGraphic = kembali;
            b.transition = Selectable.Transition.None;
            kembali.raycastTarget = true;
            b.onClick.AddListener(() =>
            {
                if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                    SceneManager.LoadScene("MainMenu");
                else Debug.LogError("MainMenu belum ada di Build Profiles.");
            });
            Teks("LabelKembali", kembali.rectTransform, "Kembali ke Main Menu", Vector2.zero, Vector2.one, 40, Color.white);
        }

        private void BuatUI()
        {
            canvasObject = new GameObject("CanvasDemoMoveAndJump",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas c = canvasObject.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 101;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasObject.GetComponent<RectTransform>();

            layarGame = new GameObject("Gameplay", typeof(RectTransform));
            layarGame.transform.SetParent(root, false);
            var game = (RectTransform)layarGame.transform;
            Tempat(game, Vector2.zero, Vector2.one);

            heartTexture = BuatTeksturHati();
            heartSprite = Sprite.Create(heartTexture, new Rect(0,0,64,64), new Vector2(.5f,.5f));
            hati = new Image[nyawa];
            for (int i = 0; i < hati.Length; i++)
            {
                float x = .024f + i * (.21f / hati.Length);
                hati[i] = Kotak("Nyawa" + (i+1), game, new Vector2(x,.9f),
                    new Vector2(x + .19f/hati.Length,.975f), Color.white);
                hati[i].sprite = heartSprite;
                hati[i].preserveAspect = true;
            }
            skor = Teks("Skor", game, "", new Vector2(.02f,.84f), new Vector2(.25f,.9f), 30, Color.white);
            var card = Kotak("KartuSoal", game, new Vector2(.26f,.72f), new Vector2(.74f,.947f), Color.white);
            judulSoal = Teks("Pertanyaan", card.rectTransform, "", new Vector2(.08f,.04f), new Vector2(.92f,.96f), 54, warnaTeks);
            gambarSoal = Kotak("GambarSoal", card.rectTransform, new Vector2(.37f,.41f), new Vector2(.63f,.94f), Color.white);
            gambarSoal.preserveAspect = true;
            var p = Kotak("BadgeSoal", game, new Vector2(.415f,.935f), new Vector2(.585f,.985f), warnaTerpilih);
            progres = Teks("Progres", p.rectTransform, "", Vector2.zero, Vector2.one, 34, Color.white);
            var t = Kotak("Timer", game, new Vector2(.81f,.9f), new Vector2(.975f,.98f), Color.white);
            timer = Teks("Waktu", t.rectTransform, "", Vector2.zero, Vector2.one, 45, warnaTeks);

            pilihanKiri = BuatBubble("JawabanKiri", game, new Vector2(.03f,.33f), new Vector2(.34f,.59f), out teksKiri);
            pilihanKanan = BuatBubble("JawabanKanan", game, new Vector2(.66f,.33f), new Vector2(.97f,.59f), out teksKanan);

            var petunjuk = Kotak("Petunjuk", game, new Vector2(.15f,.025f), new Vector2(.85f,.11f),
                new Color(0.09f,0.28f,0.45f,0.86f));
            info = Teks("Info", petunjuk.rectTransform, "", new Vector2(.02f,.05f), new Vector2(.98f,.95f), 35, Color.white);
            teksTengah = Teks("Countdown", root, "3", new Vector2(.38f,.36f), new Vector2(.62f,.66f), 160, Color.white);
            var outline = teksTengah.gameObject.AddComponent<Outline>();
            outline.effectColor = warnaTerpilih;
            outline.effectDistance = new Vector2(3,-3);
        }

        private Image BuatBubble(string nama, RectTransform parent, Vector2 min, Vector2 max,
            out TextMeshProUGUI label)
        {
            Image img = Kotak(nama, parent, min, max, Color.white);
            img.sprite = bubbleJawaban;
            // Sprite bubble berasal dari FBX. Bentuk memanjang seperti desain jawaban.
            img.preserveAspect = false;
            label = Teks("TeksJawaban", img.rectTransform, "", new Vector2(.12f,.17f),
                new Vector2(.88f,.83f), 56, warnaTeks);
            return img;
        }

        private static Image Kotak(string nama, Transform parent, Vector2 min, Vector2 max, Color warna)
        {
            var o = new GameObject(nama, typeof(RectTransform), typeof(Image));
            o.transform.SetParent(parent, false);
            Image img = o.GetComponent<Image>();
            Tempat(img.rectTransform, min, max);
            img.color = warna;
            img.raycastTarget = false;
            return img;
        }

        private TextMeshProUGUI Teks(string nama, Transform parent, string isi,
            Vector2 min, Vector2 max, float ukuran, Color warna)
        {
            var o = new GameObject(nama, typeof(RectTransform), typeof(TextMeshProUGUI));
            o.transform.SetParent(parent, false);
            var label = o.GetComponent<TextMeshProUGUI>();
            Tempat(label.rectTransform, min, max);
            if (font != null) label.font = font;
            label.text = isi;
            label.color = warna;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 16;
            label.fontSizeMax = ukuran;
            label.fontSize = ukuran;
            label.raycastTarget = false;
            return label;
        }

        private static void Tempat(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Texture2D BuatTeksturHati()
        {
            var tex = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float px = (x - 31.5f) / 28f, py = (y - 32f) / 28f;
                float a = px * px + py * py - 1f;
                float v = a*a*a - px*px*py*py*py;
                tex.SetPixel(x,y, v <= 0f ? Color.white : Color.clear);
            }
            tex.Apply();
            return tex;
        }

        private void OnDestroy()
        {
            if (canvasObject != null) Destroy(canvasObject);
            if (heartSprite != null) Destroy(heartSprite);
            if (heartTexture != null) Destroy(heartTexture);
        }
    }
}
