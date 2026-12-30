using System.Collections;
using System.Collections.Generic;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Kiniko.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // Pasang pada UI GameplayPanel (sibling CalibrationPanel).
    // Panggil BubbleGrabDemo.TerimaTangan(result) dari RecordTracking().
    public class BubbleGrabDemo : MonoBehaviour
    {
        public GameObject ModelBubble { get; set; }
        public TMP_FontAsset FontJawaban { get; set; }

        // Klip diberikan dari BubbleGrabCalibration sebelum GameplayPanel aktif.
        private AudioSource musikSource, efekSource;
        private AudioClip soundBenar, soundSalah;

        public void AturAudio(AudioClip musik, AudioClip benar, AudioClip salah)
        {
            if (musikSource == null)
            {
                musikSource = gameObject.AddComponent<AudioSource>();
                musikSource.playOnAwake = false;
                musikSource.loop = true;
                musikSource.spatialBlend = 0f;
                musikSource.volume = 0.30f;
            }

            if (efekSource == null)
            {
                efekSource = gameObject.AddComponent<AudioSource>();
                efekSource.playOnAwake = false;
                efekSource.loop = false;
                efekSource.spatialBlend = 0f;
                efekSource.volume = 1f;
            }

            musikSource.clip = musik;
            soundBenar = benar;
            soundSalah = salah;
        }

        private void PutarEfekJawaban(bool betul)
        {
            AudioClip klip = betul ? soundBenar : soundSalah;
            if (efekSource == null || klip == null) return;

            // Satu efek untuk satu jawaban; musik latar tetap berjalan.
            efekSource.Stop();
            efekSource.PlayOneShot(klip);
        }

        private void HentikanAudio()
        {
            if (musikSource != null) musikSource.Stop();
            if (efekSource != null) efekSource.Stop();
        }

        [Header("Tampilan")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite bubbleSprite;
        [SerializeField] private RectTransform areaKamera;

        // REQ-68 dan REQ-72: nilai tetap sesuai SRS KINIKO.
        private const float waktuPerSoal = 60f;
        private const int nyawaAwal = 5;

        [Header("Aturan permainan")]
        [SerializeField, Min(2f)] private float durasiTurun = 5f;
        [SerializeField, Min(0.1f)] private float jedaAntarBubbleMin = 1.2f;
        [SerializeField, Min(0.1f)] private float jedaAntarBubbleMax = 2.4f;
        [SerializeField, Min(0f)] private float jedaMunculKembali = 0.55f;
        [SerializeField, Min(0.35f)] private float durasiFeedback = 1.2f;
        [SerializeField] private bool acakSoal = false;
        [SerializeField] private bool acakJawaban = false;

        [Header("Input dan kalibrasi posisi tangan")]
        private const bool ujiKlikMouse = false;
        [SerializeField] private bool gunakanTrackingTangan = true;
        [SerializeField] private bool balikX = false;
        [SerializeField] private bool balikY = false;
        [SerializeField, Range(0, 3)] private int rotasi90 = 0;
        [SerializeField, Range(0.05f, 0.35f)] private float tahanGenggam = 0.12f;
        [SerializeField] private bool tampilkanCursorTangan = true;

        private static readonly Color Tinta = new Color32(52, 44, 94, 255);
        private static readonly Color Biru = new Color32(24, 119, 190, 255);
        private static readonly Color Benar = new Color32(30, 157, 99, 255);
        private static readonly Color Salah = new Color32(205, 62, 69, 255);
        private static readonly Color Putih = new Color32(255, 255, 255, 245);

        private readonly Color[] warnaBubble = {
            new Color32(52, 152, 219, 150),  // Biru
            new Color32(155, 89, 182, 150),  // Ungu
            new Color32(26, 188, 156, 150),  // Tosca
            new Color32(243, 156, 18, 150),  // Oranye
            new Color32(240, 98, 146, 150),  // Pink
            new Color32(239, 83, 80, 150),   // Merah
            new Color32(244, 208, 63, 150)   // Kuning
        };

        private const int JumlahBubble = 4;
        private const int JumlahPartikel = 14;
        private readonly float[] lane = { 0.24f, 0.40f, 0.60f, 0.76f };
        private readonly float[] umurBubble = new float[JumlahBubble];
        private readonly bool[] bubbleTerlihat = new bool[JumlahBubble];
        // Bubble yang sudah dipilih salah tidak boleh respawn pada soal ini.
        private readonly bool[] bubbleDihapus = new bool[JumlahBubble];
        private readonly int[] urutanJawaban = new int[JumlahBubble];
        private readonly int[] urutanMuncul = new int[JumlahBubble];
        private readonly Button[] bubbles = new Button[JumlahBubble];
        private readonly Image[] gambarBubble = new Image[JumlahBubble];
        private readonly CanvasGroup[] kelompokBubble = new CanvasGroup[JumlahBubble];
        private readonly TMP_Text[] teksBubble = new TMP_Text[JumlahBubble];
        private readonly Image[] partikel = new Image[JumlahPartikel];
        private readonly List<UnityEngine.Object> asetRuntime = new List<UnityEngine.Object>();

        // UI header digunakan bersama dengan Move and Jump.
        private const float BatasBawahHeader = .78f;
        private GameHeaderUI gameHeader;
        private RectTransform root, areaPilihan;
        private TMP_Text feedback, hasilTeks;
        private Image cursor;
        private GameObject hasilPanel, pausePanel;
        private bool dijeda;
        // Timer tetap berjalan selama feedback jawaban salah yang dapat diulang.
        private bool menungguPercobaanUlang;
        private Sprite spriteBulat, spriteBubble, spriteKartu;
        private BubbleGrabQuestion[] daftar;
        private enum Status { BelumMulai, Bermain, Feedback, Selesai }
        private Status status = Status.BelumMulai;
        private int nomor, benar, salah, waktuHabis, nyawa, dijawab;
        private float sisaWaktu;
        private long frameTerakhir;
        private bool siapGenggam;
        private double mulaiBuka = -1, mulaiTutup = -1;

        // ---- Jembatan callback MediaPipe; tidak menyentuh UI dari thread worker. ----
        private struct HandFrame
        {
            public bool valid;
            public float x, y;
            public int jariTerbuka, jariMenekuk;
            public double waktu;
            public long sequence;
        }

        private static readonly object handLock = new object();
        private static HandFrame handTerbaru;
        private static long sequence;

        private static double Jam()
        {
            return (double)System.Diagnostics.Stopwatch.GetTimestamp() /
                System.Diagnostics.Stopwatch.Frequency;
        }

        // Dipanggil pada SEMUA hasil tracking, termasuk result default saat
        // tangan tidak terlihat. Salin nilai saja; jangan menyimpan list MediaPipe.
        public static void TerimaTangan(HandLandmarkerResult result)
        {
            var frame = new HandFrame { waktu = Jam() };
            if (result.handLandmarks != null && result.handLandmarks.Count > 0)
            {
                var lm = result.handLandmarks[0].landmarks;
                if (lm != null && lm.Count >= 21)
                {
                    // Pusat telapak (wrist + empat pangkal jari).
                    frame.x = (lm[0].x + lm[5].x + lm[9].x + lm[13].x + lm[17].x) / 5f;
                    frame.y = (lm[0].y + lm[5].y + lm[9].y + lm[13].y + lm[17].y) / 5f;

                    // Ukur sudut PIP (sendi tengah) empat jari selain ibu jari.
                    // Utamakan world landmarks agar rasio gambar tidak memengaruhi sudut.
                    var world = result.handWorldLandmarks != null &&
                        result.handWorldLandmarks.Count > 0
                        ? result.handWorldLandmarks[0].landmarks : null;
                    bool gunakanWorld = world != null && world.Count >= 21;

                    for (int mcp = 5; mcp <= 17; mcp += 4)
                    {
                        int pip = mcp + 1, dip = mcp + 2;
                        double cosine;
                        if (gunakanWorld)
                        {
                            cosine = CosSudut(
                                world[mcp].x - world[pip].x,
                                world[mcp].y - world[pip].y,
                                world[mcp].z - world[pip].z,
                                world[dip].x - world[pip].x,
                                world[dip].y - world[pip].y,
                                world[dip].z - world[pip].z);
                        }
                        else
                        {
                            cosine = CosSudut(
                                lm[mcp].x - lm[pip].x,
                                lm[mcp].y - lm[pip].y,
                                lm[mcp].z - lm[pip].z,
                                lm[dip].x - lm[pip].x,
                                lm[dip].y - lm[pip].y,
                                lm[dip].z - lm[pip].z);
                        }
                        if (cosine >= -0.64) frame.jariMenekuk++;
                        else if (cosine <= -0.82) frame.jariTerbuka++;
                    }

                    frame.valid = frame.x >= 0 && frame.x <= 1 &&
                        frame.y >= 0 && frame.y <= 1 &&
                        !float.IsNaN(frame.x) && !float.IsNaN(frame.y);
                }
            }

            lock (handLock)
            {
                frame.sequence = ++sequence;
                handTerbaru = frame;
            }
        }

        private static double CosSudut(double ax, double ay, double az,
            double bx, double by, double bz)
        {
            double ukuran = System.Math.Sqrt(
                (ax * ax + ay * ay + az * az) * (bx * bx + by * by + bz * bz));
            if (ukuran < 1e-12) return double.NaN;
            return (ax * bx + ay * by + az * bz) / ukuran;
        }

        private static bool AmbilHand(out HandFrame frame)
        {
            lock (handLock) frame = handTerbaru;
            return frame.valid && Jam() - frame.waktu <= 0.5;
        }

        private void ResetGenggam()
        {
            siapGenggam = false;
            mulaiBuka = mulaiTutup = -1;
        }

        private void OnEnable()
        {
            if (GetComponent<RectTransform>() == null)
            {
                Debug.LogError("[KINIKO] BubbleGrabDemo harus dipasang pada UI GameplayPanel.", this);
                return;
            }
            if (root == null) BuatUI();
            MulaiDemo();
        }

        private void OnDisable()
        {
            HentikanAudio();
            StopAllCoroutines();
            status = Status.BelumMulai;
            dijeda = false;
            menungguPercobaanUlang = false;
            if (pausePanel != null) pausePanel.SetActive(false);
            ResetGenggam();
        }

        private void OnDestroy()
        {
            // GameHeaderUI memiliki sprite dan texture runtime sendiri.
            gameHeader?.Dispose();
            gameHeader = null;
            if (musikSource != null) Destroy(musikSource);
            if (efekSource != null) Destroy(efekSource);

            // Hanya hapus texture/sprite buatan runtime, bukan asset Inspector.
            for (int i = asetRuntime.Count - 1; i >= 0; i--)
                if (asetRuntime[i] != null) Destroy(asetRuntime[i]);
        }

        public void MulaiDemo()
        {
            if (root == null) return;
            HentikanAudio();
            StopAllCoroutines();
            dijeda = false;
            menungguPercobaanUlang = false;
            pausePanel.SetActive(false);
            hasilPanel.SetActive(false);
            gameHeader.Tampilkan(true);
            SembunyikanPartikel();
            // Titik integrasi data soal dari API kelak.
            daftar = BubbleGrabDemoQuestions.BuatSoal();

            if (daftar == null || daftar.Length == 0)
            {
                status = Status.Selesai;
                gameHeader.TampilkanSoal("Belum ada soal.", null, 0, 0);
                gameHeader.SetTimer(0f);
                gameHeader.SetNyawa(0);
                areaPilihan.gameObject.SetActive(false);
                return;
            }

            if (acakSoal)
                for (int i = daftar.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    var q = daftar[i];
                    daftar[i] = daftar[j];
                    daftar[j] = q;
                }

            nomor = benar = salah = waktuHabis = dijawab = 0;
            nyawa = nyawaAwal;
            PerbaruiHati();
            areaPilihan.gameObject.SetActive(true);
            TampilkanSoal();

            // Mulai musik hanya setelah gameplay dan soal siap.
            // Main Lagi mengulang musik dari awal.
            if (musikSource != null && musikSource.clip != null)
                musikSource.Play();
        }

        private void TampilkanSoal()
        {
            BubbleGrabQuestion q = daftar[nomor];
            gameHeader.TampilkanSoal(q.Pertanyaan, q.Gambar,
                nomor + 1, daftar.Length);
            feedback.text = "";
            feedback.color = Tinta;
            feedback.transform.parent.gameObject.SetActive(false);
            menungguPercobaanUlang = false;
            sisaWaktu = waktuPerSoal;
            PerbaruiTimer();

            for (int i = 0; i < JumlahBubble; i++) urutanJawaban[i] = i;
            if (acakJawaban)
                for (int i = JumlahBubble - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int temp = urutanJawaban[i];
                    urutanJawaban[i] = urutanJawaban[j];
                    urutanJawaban[j] = temp;
                }

            ResetGenggam();
            lock (handLock) frameTerakhir = handTerbaru.sequence;
            SembunyikanPartikel();
            AcakJadwalMunculBubble();
            for (int i = 0; i < JumlahBubble; i++)
            {
                teksBubble[i].text = q.Jawaban[urutanJawaban[i]];
                kelompokBubble[i].alpha = 1f;
                gambarBubble[i].rectTransform.localScale = Vector3.one;

                // Semua posisi awal berasal dari jadwal kemunculan acak.
                // Bubble menunggu giliran di atas, bukan langsung berada di tengah.
                bubbleDihapus[i] = false;
                bubbleTerlihat[i] = false;
                bubbles[i].gameObject.SetActive(false);
                bubbles[i].interactable = ujiKlikMouse;
                gambarBubble[i].raycastTarget = ujiKlikMouse;
            }
            status = Status.Bermain;
            LayoutBubble(0);
        }

        private void Update()
        {
            if (dijeda) return;

            bool feedbackUlang = status == Status.Feedback && menungguPercobaanUlang;
            if (status != Status.Bermain && !feedbackUlang) return;

            // REQ-72: timer tidak berhenti selama feedback jawaban salah.
            float dt = Time.unscaledDeltaTime;
            sisaWaktu = Mathf.Max(0, sisaWaktu - dt);
            PerbaruiTimer();
            if (sisaWaktu <= 0)
            {
                // Jika efek bubble salah masih berjalan, coroutine itu sendiri
                // menangani timeout setelah pop selesai. Jangan mulai dua coroutine.
                if (!feedbackUlang) JawabanHabis();
                return;
            }

            LayoutBubble(dt);

            // Bubble lain tetap bergerak selama feedback, tetapi input dikunci
            // sebentar supaya satu genggaman tidak tercatat sebagai dua jawaban.
            if (feedbackUlang) return;

            if (gunakanTrackingTangan) UpdateTangan();
            else cursor.gameObject.SetActive(false);
        }

        // Apply the same tint to the fallback sprite and the rendered FBX.
        private void AturWarnaBubble(int indeks, Color warna)
        {
            gambarBubble[indeks].color = warna;

            if (bubbles[indeks].targetGraphic != null)
                bubbles[indeks].targetGraphic.color = warna;
        }

        // Randomize only on a new question or on respawn, not every frame.
        private void AcakWarnaBubble(int indeks)
        {
            int pilihan = Random.Range(0, warnaBubble.Length);

            // Avoid repeating the previous color of the same bubble.
            if (warnaBubble.Length > 1 &&
                warnaBubble[pilihan] == gambarBubble[indeks].color)
            {
                pilihan = (pilihan + Random.Range(1, warnaBubble.Length))
                    % warnaBubble.Length;
            }

            AturWarnaBubble(indeks, warnaBubble[pilihan]);
        }

        private void AcakJadwalMunculBubble()
        {
            // Setiap soal memiliki urutan jalur dan interval kemunculan yang acak.
            // Tidak mengubah pemetaan pilihan jawaban atau indeks jawaban benar.
            for (int i = 0; i < JumlahBubble; i++)
                urutanMuncul[i] = i;

            for (int i = JumlahBubble - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int temp = urutanMuncul[i];
                urutanMuncul[i] = urutanMuncul[j];
                urutanMuncul[j] = temp;
            }

            float jedaMin = Mathf.Max(0.1f, jedaAntarBubbleMin);
            float jedaMax = Mathf.Max(jedaMin, jedaAntarBubbleMax);
            float waktuMuncul = 0f;

            for (int i = 0; i < JumlahBubble; i++)
            {
                // Umur negatif menahan bubble di luar area sampai giliran muncul.
                umurBubble[urutanMuncul[i]] = -waktuMuncul;

                if (i + 1 < JumlahBubble)
                    waktuMuncul += Random.Range(jedaMin, jedaMax);
            }
        }

        private void LayoutBubble(float dt)
        {
            Rect r = areaPilihan.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float durasi = Mathf.Max(2f, durasiTurun);
            float cycle = durasi + Mathf.Max(0f, jedaMunculKembali);
            // Ukuran proporsional dengan layar; bubble berbentuk bulat.
            float lebar = Mathf.Min(r.width * 0.153f, r.height * 0.35f);
            float tinggi = lebar;
            for (int i = 0; i < JumlahBubble; i++)
            {
                // Jangan respawn bubble yang sudah salah dipilih.
                // Efek pecah pada bubble tersebut dikendalikan coroutine.
                if (bubbleDihapus[i]) continue;

                float umurSebelum = umurBubble[i];
                float umurBerikut = umurSebelum + dt;

                // Jangan membungkus umur negatif dengan Repeat: bubble yang
                // sedang menunggu giliran harus tetap tersembunyi.
                if (umurBerikut < 0f)
                {
                    umurBubble[i] = umurBerikut;
                    bubbleTerlihat[i] = false;
                    if (bubbles[i].gameObject.activeSelf)
                        bubbles[i].gameObject.SetActive(false);
                    continue;
                }

                umurBubble[i] = Mathf.Repeat(umurBerikut, cycle);
                bool tampil = umurBubble[i] < durasi;
                bubbleTerlihat[i] = tampil;

                // Detect respawn even when the respawn delay is set to zero.
                bool kembaliKeAtas = umurBubble[i] < umurSebelum || dt >= cycle;
                if (tampil && (kembaliKeAtas || !bubbles[i].gameObject.activeSelf))
                    AcakWarnaBubble(i);

                if (bubbles[i].gameObject.activeSelf != tampil)
                    bubbles[i].gameObject.SetActive(tampil);
                if (!tampil) continue;

                RectTransform rt = gambarBubble[i].rectTransform;
                rt.sizeDelta = new Vector2(lebar, tinggi);

                float t = umurBubble[i] / durasi;
                float geser = Mathf.Sin(t * 6.28318f + i * 2.1f) * r.width * 0.008f;
                float px = Mathf.Lerp(r.xMin, r.xMax, lane[i]) + geser;
                // Bubble masuk secara alami dari luar batas atas, sedikit demi
                // sedikit, lalu keluar dari batas bawah sebelum respawn.
                float py = Mathf.Lerp(r.yMax + tinggi * 0.5f,
                    r.yMin - tinggi * 0.5f, t);

                rt.anchoredPosition = new Vector2(px, py);
                // RectMask2D membatasi bubble agar tidak menutupi HUD.
            }
        }

        private void PerbaruiTimer()
        {
            gameHeader.SetTimer(sisaWaktu);
        }

        private void PerbaruiHati()
        {
            gameHeader.SetNyawa(nyawa);
        }

        private Vector2 TanganKeScreen(HandFrame frame)
        {
            // MediaPipe memakai origin kiri-atas; Unity UI kiri-bawah.
            Vector2 p = new Vector2(frame.x, 1f - frame.y);
            for (int i = 0; i < rotasi90; i++) p = new Vector2(p.y, 1f - p.x);
            if (balikX) p.x = 1f - p.x;
            if (balikY) p.y = 1f - p.y;

            RectTransform referensi = areaKamera != null ? areaKamera : root;
            Rect rect = referensi.rect;
            Vector3 world = referensi.TransformPoint(new Vector3(
                Mathf.Lerp(rect.xMin, rect.xMax, p.x),
                Mathf.Lerp(rect.yMin, rect.yMax, p.y), 0));
            return RectTransformUtility.WorldToScreenPoint(KameraUI(referensi), world);
        }

        private static Camera KameraUI(RectTransform rt)
        {
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            Canvas c = canvas.rootCanvas;
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return c.worldCamera != null ? c.worldCamera : Camera.main;
        }

        private void UpdateTangan()
        {
            if (!AmbilHand(out HandFrame frame))
            {
                cursor.gameObject.SetActive(false);
                ResetGenggam();
                return;
            }

            Vector2 posScreen = TanganKeScreen(frame);
            if (tampilkanCursorTangan &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    root, posScreen, KameraUI(root), out Vector2 pos))
            {
                cursor.gameObject.SetActive(true);
                cursor.rectTransform.anchoredPosition = pos;
                cursor.color = new Color32(22, 120, 191, 255);
            }
            else cursor.gameObject.SetActive(false);

            // Jangan menghitung satu hasil MediaPipe berulang sebagai beberapa frame.
            if (frame.sequence == frameTerakhir) return;
            frameTerakhir = frame.sequence;

            // Wajib membuka >= 3 jari sebelum sebuah genggaman dapat memilih bubble.
            // Tangan hilang atau tetap menggenggam saat pergantian soal tidak memilih lagi.
            if (frame.jariTerbuka >= 3)
            {
                mulaiTutup = -1;
                if (mulaiBuka < 0) mulaiBuka = frame.waktu;
                if (frame.waktu - mulaiBuka >= 0.10) siapGenggam = true;
                return;
            }

            mulaiBuka = -1;
            if (frame.jariMenekuk >= 3 && siapGenggam)
            {
                if (mulaiTutup < 0) mulaiTutup = frame.waktu;
                if (frame.waktu - mulaiTutup >= tahanGenggam)
                {
                    siapGenggam = false;
                    mulaiTutup = -1;
                    int indeks = BubblePadaTitik(posScreen);
                    if (indeks >= 0) PilihBubble(indeks);
                }
            }
            else mulaiTutup = -1;
        }

        private int BubblePadaTitik(Vector2 posScreen)
        {
            Camera cam = KameraUI(areaPilihan);
            if (!RectTransformUtility.RectangleContainsScreenPoint(areaPilihan, posScreen, cam))
                return -1;

            int hasil = -1;
            float terdekat = float.MaxValue;
            for (int i = 0; i < JumlahBubble; i++)
            {
                if (bubbleDihapus[i] || !bubbleTerlihat[i] ||
                    !bubbles[i].gameObject.activeInHierarchy) continue;
                RectTransform rt = gambarBubble[i].rectTransform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, posScreen, cam, out Vector2 p))
                    continue;
                Rect r = rt.rect;
                float dx = (p.x - r.center.x) / Mathf.Max(1f, r.width * 0.5f);
                float dy = (p.y - r.center.y) / Mathf.Max(1f, r.height * 0.5f);
                float d = dx * dx + dy * dy;
                if (d <= 1f && d < terdekat)
                {
                    hasil = i;
                    terdekat = d;
                }
            }
            return hasil;
        }

        // Input mouse untuk pengujian dan input hand tracking memakai jalur yang sama.
        public void PilihBubble(int indeks)
        {
            if (dijeda || status != Status.Bermain || sisaWaktu <= 0f ||
                indeks < 0 || indeks >= JumlahBubble || bubbleDihapus[indeks] ||
                !bubbleTerlihat[indeks] || !bubbles[indeks].gameObject.activeInHierarchy)
                return;

            status = Status.Feedback;
            BubbleGrabQuestion q = daftar[nomor];
            bool betul = urutanJawaban[indeks] == q.IndeksBenar;
            PutarEfekJawaban(betul);

            if (betul)
            {
                benar++;
                dijawab++; // Satu pertanyaan selesai, bukan satu percobaan.
            }
            else
            {
                salah++;
                nyawa = Mathf.Max(0, nyawa - 1);
                if (nyawa <= 0) dijawab++;
            }

            menungguPercobaanUlang = !betul && nyawa > 0;
            bubbleDihapus[indeks] = true;
            bubbleTerlihat[indeks] = false;

            PerbaruiHati();
            ResetGenggam();
            cursor.gameObject.SetActive(false);

            // REQ-88: jangan tampilkan jawaban benar saat siswa salah.
            SetFeedback(betul ? "Hebat! Jawaban benar!"
                : (nyawa > 0 ? "Belum tepat. Coba lagi!" : "Belum tepat. Nyawa habis!"),
                betul);

            for (int i = 0; i < JumlahBubble; i++)
            {
                bubbles[i].interactable = false;
                gambarBubble[i].raycastTarget = false;
                // Pada percobaan ulang, pilihan lain tetap tersedia.
                if (!menungguPercobaanUlang && i != indeks)
                    bubbles[i].gameObject.SetActive(false);
            }

            StartCoroutine(PecahDanLanjut(indeks, betul));
        }

        private void JawabanHabis()
        {
            // Timeout hanya dapat diproses sekali, baik saat bermain maupun
            // saat feedback percobaan ulang mencapai nol.
            if (status != Status.Bermain &&
                !(status == Status.Feedback && menungguPercobaanUlang))
                return;

            status = Status.Feedback;
            menungguPercobaanUlang = false;
            sisaWaktu = 0f;
            PerbaruiTimer();
            waktuHabis++;
            dijawab++;
            nyawa = Mathf.Max(0, nyawa - 1);
            PerbaruiHati();
            ResetGenggam();
            cursor.gameObject.SetActive(false);
            for (int i = 0; i < JumlahBubble; i++)
            {
                bubbleTerlihat[i] = false;
                bubbles[i].interactable = false;
                gambarBubble[i].raycastTarget = false;
                bubbles[i].gameObject.SetActive(false);
            }
            SetFeedback("Waktu habis!", false);
            StartCoroutine(PecahDanLanjut(-1, false));
        }

        private void SetFeedback(string isi, bool betul)
        {
            feedback.transform.parent.gameObject.SetActive(true);
            feedback.text = isi;
            feedback.color = betul ? Benar : Salah;
        }

        private IEnumerator PecahDanLanjut(int indeks, bool betul)
        {
            float pop = 0.36f;
            if (indeks >= 0)
            {
                RectTransform rt = gambarBubble[indeks].rectTransform;
                Vector2 pusat = rt.anchoredPosition;
                float radius = rt.sizeDelta.x * 0.62f;
                float ukuran = Mathf.Clamp(rt.sizeDelta.x * 0.095f, 9, 36);
                Color warna = betul ? Benar : Salah;
                AturWarnaBubble(indeks, warna);

                for (int i = 0; i < partikel.Length; i++)
                {
                    partikel[i].rectTransform.sizeDelta = Vector2.one * ukuran;
                    partikel[i].rectTransform.anchoredPosition = pusat;
                    partikel[i].color = warna;
                    partikel[i].gameObject.SetActive(true);
                }

                float waktupop = 0f;
                while (waktupop < pop)
                {
                    if (dijeda)
                    {
                        yield return null;
                        continue;
                    }

                    float t = Mathf.Clamp01(waktupop / pop);
                    rt.localScale = Vector3.one * (1f + t * 0.40f);
                    kelompokBubble[indeks].alpha = Mathf.Clamp01(1f - t * 2.6f);
                    for (int i = 0; i < partikel.Length; i++)
                    {
                        float a = i * Mathf.PI * 2f / partikel.Length;
                        Vector2 arah = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float jarak = radius * (i % 2 == 0 ? 1f : 0.66f) *
                            (1f - Mathf.Pow(1f - t, 2f));
                        var p = partikel[i];
                        p.rectTransform.anchoredPosition = pusat + arah * jarak;
                        p.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 0.2f, t);
                        p.color = new Color(warna.r, warna.g, warna.b, 1f - t);
                    }
                    waktupop += Time.unscaledDeltaTime;
                    yield return null;
                }

                bubbles[indeks].gameObject.SetActive(false);
                SembunyikanPartikel();
            }

            // Hitung durasi feedback hanya saat permainan tidak dijeda.
            float sisaFeedback = Mathf.Max(0, durasiFeedback - (indeks >= 0 ? pop : 0));
            while (dijeda || (sisaFeedback > 0f &&
                (!menungguPercobaanUlang || sisaWaktu > 0f)))
            {
                yield return null;
                if (!dijeda) sisaFeedback -= Time.unscaledDeltaTime;
            }

            if (menungguPercobaanUlang)
            {
                // Timer dapat habis saat bubble salah masih pecah. Proses
                // timeout setelah animasi, bukan dengan coroutine bersamaan.
                if (sisaWaktu <= 0f)
                    JawabanHabis();
                else
                    LanjutSoalYangSama();
                yield break;
            }

            // Hanya jawaban benar, timeout, atau nyawa habis mencapai cabang ini.
            if (nyawa <= 0 || nomor + 1 >= daftar.Length)
                TampilkanHasil();
            else
            {
                nomor++;
                TampilkanSoal();
            }
        }

        private void LanjutSoalYangSama()
        {
            menungguPercobaanUlang = false;
            feedback.text = "";
            feedback.transform.parent.gameObject.SetActive(false);
            ResetGenggam();
            lock (handLock) frameTerakhir = handTerbaru.sequence;

            // Jangan panggil TampilkanSoal(): nomor, waktu, dan posisi
            // bubble lain harus tetap sama, bukan diinisialisasi ulang.
            for (int i = 0; i < JumlahBubble; i++)
            {
                bool bolehDipilih = !bubbleDihapus[i] && ujiKlikMouse;
                bubbles[i].interactable = bolehDipilih;
                gambarBubble[i].raycastTarget = bolehDipilih;
            }

            status = Status.Bermain;
        }

        private void SembunyikanPartikel()
        {
            foreach (Image p in partikel) if (p != null) p.gameObject.SetActive(false);
        }

        private void TampilkanHasil()
        {
            status = Status.Selesai;
            menungguPercobaanUlang = false;
            // Musik berhenti; efek jawaban terakhir boleh selesai diputar.
            if (musikSource != null) musikSource.Stop();
            areaPilihan.gameObject.SetActive(false);
            cursor.gameObject.SetActive(false);
            feedback.transform.parent.gameObject.SetActive(false);
            gameHeader.TampilkanSoal(nyawa <= 0 ? "Nyawa habis!" : "Permainan selesai!",
                null, nomor + 1, daftar.Length);
            gameHeader.SetTimer(0f);
            int totalSoal = daftar != null ? daftar.Length : 0;
            hasilTeks.text = $"Jawaban benar : {benar}/{totalSoal}";

            hasilPanel.transform.SetAsLastSibling();
            hasilPanel.SetActive(true);
        }

        // ---- UI runtime; tidak perlu membuat 4 GameObject bubble secara manual. ----
        private void BuatUI()
        {
            root = RectUI("BubbleGrabDemoUI", transform, Vector2.zero, Vector2.one);
            spriteKartu = BuatSpriteKartu();
            spriteBulat = BuatSpriteBulat(false);
            spriteBubble = bubbleSprite != null ? bubbleSprite : BuatSpriteBulat(true);

            BubbleGrabModelVisual modelVisual =
                gameObject.AddComponent<BubbleGrabModelVisual>();

            bool adaModel = modelVisual.SiapkanModel(ModelBubble);

            // Empat bubble di area kamera, HUD selalu di atas.
            areaPilihan = RectUI("AreaBubble", root, new Vector2(0, 0.01f),
                new Vector2(1, BatasBawahHeader));
            areaPilihan.gameObject.AddComponent<RectMask2D>();

            for (int i = 0; i < JumlahBubble; i++)
            {
                Image img = Gambar($"Bubble{i + 1}", areaPilihan,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), warnaBubble[i], spriteBubble);
                img.rectTransform.sizeDelta = new Vector2(240, 240);
                img.raycastTarget = ujiKlikMouse;
                CanvasGroup group = img.gameObject.AddComponent<CanvasGroup>();
                Button btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.transition = Selectable.Transition.None;
                btn.interactable = false;
                gambarBubble[i] = img;
                kelompokBubble[i] = group;
                bubbles[i] = btn;

                if (adaModel)
                {
                    modelVisual.Pasang(img, btn);
                }
                teksBubble[i] = Teks("Jawaban", img.transform,
                    new Vector2(.06f, .15f),
                    new Vector2(.94f, .85f), 52, Color.white);

                if (FontJawaban != null)
                {
                    teksBubble[i].font = FontJawaban;
                    teksBubble[i].fontSharedMaterial = FontJawaban.material;
                    teksBubble[i].fontStyle = FontStyles.Normal;
                    teksBubble[i].color = Color.white;
                }
            }

            for (int i = 0; i < JumlahPartikel; i++)
            {
                partikel[i] = Gambar($"PartikelPecah{i}", areaPilihan,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), Color.white, spriteBulat);
                partikel[i].gameObject.SetActive(false);
            }

            // Gunakan komponen header bersama, bukan membuat HUD kedua.
            gameHeader = new GameHeaderUI(root, font,
                nyawaAwal, BukaPause, BatasBawahHeader);

            Image papan = Kartu("FeedbackPanel", root,
                new Vector2(.22f, .035f), new Vector2(.78f, .145f), Putih);
            feedback = Teks("Feedback", papan.transform, new Vector2(.025f, .05f),
                new Vector2(.975f, .95f), 43, Tinta);
            papan.gameObject.SetActive(false);

            cursor = Gambar("CursorTelapak", root,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Color32(22, 120, 191, 255), spriteBulat);
            cursor.rectTransform.sizeDelta = new Vector2(30f, 30f);
            cursor.gameObject.SetActive(false);

            // Pop-up hasil permainan. Latar kamera tetap terlihat di balik overlay.
            Image overlayHasil = Gambar("Hasil", root, Vector2.zero, Vector2.one,
                new Color32(12, 26, 46, 115));
            overlayHasil.raycastTarget = true;
            hasilPanel = overlayHasil.gameObject;

            Image hasil = Kartu("KartuHasil", overlayHasil.transform,
                new Vector2(.17f, .14f), new Vector2(.83f, .86f), Color.white);
            hasil.raycastTarget = true;

            Color warnaJudul = new Color32(23, 101, 154, 255);
            Color warnaSubjudul = new Color32(104, 127, 147, 255);
            Color warnaBingkai = new Color32(184, 210, 228, 255);

            Teks("JudulHasil", hasil.transform,
                new Vector2(.08f, .74f), new Vector2(.92f, .93f),
                92, warnaJudul).text = "Kamu Hebat";

            Teks("LabelSkor", hasil.transform,
                new Vector2(.15f, .62f), new Vector2(.85f, .73f),
                50, warnaSubjudul).text = "Skor Akhir";

            Image kartuSkor = BuatBingkaiHasil("KartuSkor", hasil.transform,
                new Vector2(.23f, .34f), new Vector2(.77f, .58f),
                warnaBingkai);
            hasilTeks = Teks("Skor", kartuSkor.transform,
                new Vector2(.04f, .08f), new Vector2(.96f, .92f),
                84, warnaJudul);
            hasilTeks.richText = true;
            hasilTeks.text = "Jawaban benar : 0/0";

            // Tombol di kiri kembali ke pemilihan mode, di kanan mengulang demo.
            BuatTombol(hasil.transform, "Kembali ke Menu",
                new Vector2(.09f, .10f), new Vector2(.47f, .25f),
                Biru, KembaliMenu, true);
            BuatTombol(hasil.transform, "Main Lagi",
                new Vector2(.53f, .10f), new Vector2(.91f, .25f),
                Biru, MulaiDemo);

            hasilPanel.SetActive(false);

            BuatPausePanel();
        }

        // Tombol pause berasal dari GameHeaderUI. Gunakan jeda lokal agar
        // kamera dan MediaPipe tetap berjalan tanpa mengubah Time.timeScale.
        private void BuatPausePanel()
        {
            Image overlay = Gambar("PausePanel", root, Vector2.zero, Vector2.one,
                new Color32(12, 26, 46, 115));
            overlay.raycastTarget = true;
            pausePanel = overlay.gameObject;

            Image kartu = Kartu("KartuPause", overlay.transform,
                new Vector2(.23f, .28f), new Vector2(.77f, .72f), Color.white);
            kartu.raycastTarget = true;

            Teks("JudulPause", kartu.transform, new Vector2(.08f, .60f),
                new Vector2(.92f, .90f), 64, Biru).text = "Permainan Dijeda";

            BuatTombol(kartu.transform, "Kembali ke Menu",
                new Vector2(.06f, .14f), new Vector2(.48f, .44f),
                Biru, KembaliMenu, true);
            BuatTombol(kartu.transform, "Lanjutkan",
                new Vector2(.52f, .14f), new Vector2(.94f, .44f),
                Biru, Lanjutkan);

            pausePanel.SetActive(false);
        }

        private void BukaPause()
        {
            if (dijeda || (status != Status.Bermain && status != Status.Feedback))
                return;

            dijeda = true;
            if (musikSource != null) musikSource.Pause();
            if (efekSource != null) efekSource.Pause();
            ResetGenggam();
            cursor.gameObject.SetActive(false);

            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
        }

        private void Lanjutkan()
        {
            if (!dijeda) return;

            // Pemain harus membuka tangan lagi setelah resume, agar tidak
            // memilih jawaban tanpa sengaja dari frame saat pause.
            ResetGenggam();
            lock (handLock) frameTerakhir = handTerbaru.sequence;
            pausePanel.SetActive(false);
            dijeda = false;
            if (musikSource != null) musikSource.UnPause();
            if (efekSource != null) efekSource.UnPause();
        }

        private void KembaliMenu()
        {
            HentikanAudio();
            // Pertahankan navigasi MainMenu yang sudah ada di KINIKO.
            Kiniko.UI.MainMenuController.ReturnToModeSelect();
        }

        // Rounded outline drawn with two overlapping UI images.
        private Image BuatBingkaiHasil(string nama, Transform parent,
            Vector2 min, Vector2 max, Color warna)
        {
            Image bingkai = Kartu(nama, parent, min, max, warna);
            Image isi = Kartu("IsiPutih", bingkai.transform,
                Vector2.zero, Vector2.one, Color.white);
            isi.rectTransform.offsetMin = new Vector2(3f, 3f);
            isi.rectTransform.offsetMax = new Vector2(-3f, -3f);
            return bingkai;
        }

        private void BuatTombol(Transform parent, string isi, Vector2 min, Vector2 max,
            Color warna, UnityEngine.Events.UnityAction aksi, bool outline = false)
        {
            Image img = outline
                ? BuatBingkaiHasil(isi, parent, min, max, warna)
                : Kartu(isi, parent, min, max, warna);

            img.raycastTarget = true;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(aksi);
            Teks("Label", img.transform, new Vector2(.025f, .05f), new Vector2(.975f, .95f),
                48, outline ? warna : Color.white).text = isi;
        }

        private static RectTransform RectUI(string nama, Transform induk, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = min; rt.anchorMax = max;
            rt.pivot = new Vector2(.5f, .5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Image Gambar(string nama, Transform induk, Vector2 min, Vector2 max,
            Color warna, Sprite sprite = null)
        {
            Image img = RectUI(nama, induk, min, max).gameObject.AddComponent<Image>();
            img.color = warna;
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private Image Kartu(string nama, Transform induk, Vector2 min, Vector2 max, Color warna)
        {
            Image img = Gambar(nama, induk, min, max, warna, spriteKartu);
            img.type = Image.Type.Sliced;
            return img;
        }

        private TMP_Text Teks(string nama, Transform induk, Vector2 min, Vector2 max, float ukuran, Color warna)
        {
            TextMeshProUGUI t = RectUI(nama, induk, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontStyle = FontStyles.Bold;
            t.color = warna;
            t.alignment = TextAlignmentOptions.Center;
            t.fontSize = ukuran;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14f;
            t.fontSizeMax = ukuran;
            t.raycastTarget = false;
            return t;
        }

        // Aset sederhana dibuat runtime; tidak membutuhkan asset baru di Git.
        private Sprite BuatSpriteKartu()
        {
            const int n = 96, rad = 32;
            Texture2D tex = Tekstur(n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + .5f - n * .5f) - (n * .5f - rad), 0);
                    float dy = Mathf.Max(Mathf.Abs(y + .5f - n * .5f) - (n * .5f - rad), 0);
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));
            asetRuntime.Add(s);
            return s;
        }

        private Sprite BuatSpriteBulat(bool glossy)
        {
            const int n = 160;
            Texture2D tex = Tekstur(n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2((x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1);
                    float d = p.magnitude;
                    float a = Mathf.Clamp01((.985f - d) * n * .5f);
                    float v = 1f;
                    if (glossy)
                    {
                        float ring = Mathf.Exp(-Mathf.Pow((d - .90f) / .045f, 2));
                        float kilau = Mathf.Exp(-new Vector2(p.x + .45f, p.y - .45f).sqrMagnitude / .04f);
                        v = Mathf.Clamp01(.77f + .13f * (p.y + 1f) * .5f + .21f * ring + .28f * kilau);
                    }
                    tex.SetPixel(x, y, new Color(v, v, v, a));
                }
            return JadiSprite(tex, n);
        }

        private Texture2D Tekstur(int n)
        {
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            asetRuntime.Add(tex);
            return tex;
        }

        private Sprite JadiSprite(Texture2D tex, int n)
        {
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect);
            asetRuntime.Add(s);
            return s;
        }
    }
}