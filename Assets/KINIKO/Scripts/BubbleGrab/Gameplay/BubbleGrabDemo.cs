using System.Collections;
using System.Collections.Generic;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Kiniko.Device;
using Kiniko.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Kiniko.Gameplay
{
    // Pasang pada UI GameplayPanel (sibling CalibrationPanel).
    // Panggil BubbleGrabDemo.TerimaTangan(result) dari RecordTracking().
    public class BubbleGrabDemo : MonoBehaviour
    {
        public GameObject ModelBubble { get; set; }
        public Material MaterialBubble { get; set; }
        private BubbleGrabModelVisual modelVisual;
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

        private void HentikanAudio(bool hentikanCountdown = true)
        {
            if (musikSource != null) musikSource.Stop();
            if (efekSource != null) efekSource.Stop();
            if (hentikanCountdown && countdownSource != null) countdownSource.Stop();
        }

        // Diisi oleh BubbleGrabCalibration sebelum GameplayPanel aktif.
        public void AturCountdownGameplay(AudioClip suara, TMP_FontAsset fontUntukCountdown,
            CountdownHeaderUI header, RectTransform webcam)
        {
            suaraCountdownGameplay = suara;
            fontCountdownGameplay = fontUntukCountdown;
            headerCountdownGameplay = header;
            areaWebcamPopup = webcam;
        }

        private void BunyikanCountdownGameplay()
        {
            if (suaraCountdownGameplay == null) return;
            if (countdownSource == null)
            {
                countdownSource = gameObject.AddComponent<AudioSource>();
                countdownSource.playOnAwake = false;
                countdownSource.loop = false;
                countdownSource.spatialBlend = 0f;
                countdownSource.volume = .8f;
            }

            countdownSource.Stop();
            countdownSource.clip = suaraCountdownGameplay;
            countdownSource.Play();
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
        private const int JumlahPartikel = 18;
        // Parameter gerak diacak setiap bubble mulai turun, bukan setiap frame.
        private readonly float[] pusatGerakBubble = new float[JumlahBubble];
        private readonly float[] amplitudoGoyang = new float[JumlahBubble];
        private readonly float[] faseGoyang = new float[JumlahBubble];
        private readonly float[] frekuensiGoyang = new float[JumlahBubble];
        private readonly float[] faseUkuran = new float[JumlahBubble];
        private readonly float[] frekuensiUkuran = new float[JumlahBubble];
        private const float VariasiUkuranBubble = 0.04f;
        private readonly float[] umurBubble = new float[JumlahBubble];
        private readonly bool[] bubbleTerlihat = new bool[JumlahBubble];
        // Bubble yang sudah dipilih salah tidak boleh respawn pada soal ini.
        private readonly bool[] bubbleDihapus = new bool[JumlahBubble];
        private readonly int[] urutanJawaban = new int[JumlahBubble];
        private readonly int[] urutanMuncul = new int[JumlahBubble];
        private readonly Button[] bubbles = new Button[JumlahBubble];
        private readonly Image[] gambarBubble = new Image[JumlahBubble];
        private readonly Image[] gambarJawaban = new Image[JumlahBubble];
        private readonly CanvasGroup[] kelompokBubble = new CanvasGroup[JumlahBubble];
        private readonly TMP_Text[] teksBubble = new TMP_Text[JumlahBubble];
        private readonly Image[] partikel = new Image[JumlahPartikel];

        // Satu set partikel dipakai ulang setiap kali bubble pecah.
        private struct GerakPercikan
        {
            public Vector2 arah;
            public float radiusAwal, jarakTerbang, umur;
            public Color warna;
        }

        private readonly GerakPercikan[] gerakPercikan = new GerakPercikan[JumlahPartikel];
        private readonly List<UnityEngine.Object> asetRuntime = new List<UnityEngine.Object>();

        // UI header digunakan bersama dengan Move and Jump.
        private const float BatasBawahHeader = .78f;
        private GameHeaderUI gameHeader;
        private RectTransform root, areaPilihan;
        private TMP_Text feedback;
        private GameResultUI hasilUI;
        private GameResultHeaderUI headerHasilAktif;
        private RectTransform areaPopupHasil;
        private Image cursor;
        private GameObject hasilPanel, pausePanel;
        private RectTransform areaPopupPause, menuPause, menuKonfirmasi;
        private TMP_Text teksCountdownGameplay;
        private Material materialCountdownGameplay;
        private TMP_FontAsset fontCountdownGameplay;
        private CountdownHeaderUI headerCountdownGameplay;
        private CountdownHeaderUI headerCountdownAktif;
        private RectTransform areaWebcamPopup;
        private AudioClip suaraCountdownGameplay;
        private AudioSource countdownSource;
        private bool sedangCountdownGameplay;
        private static readonly Color WarnaBiruPause = new Color32(23, 121, 189, 255);
        private static readonly Color WarnaTeksPause = new Color32(35, 42, 54, 255);
        private readonly Vector3[] sudutPopupPause = new Vector3[4];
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
            TutupPauseDanCountdown();
            SembunyikanHasil();
            ResetGenggam();
        }

        private void OnDestroy()
        {
            // GameHeaderUI memiliki sprite dan texture runtime sendiri.
            gameHeader?.Dispose();
            gameHeader = null;
            if (musikSource != null) Destroy(musikSource);
            if (efekSource != null) Destroy(efekSource);
            if (countdownSource != null) Destroy(countdownSource);
            if (materialCountdownGameplay != null) Destroy(materialCountdownGameplay);
            SembunyikanHeaderCountdownGameplay();
            SembunyikanHeaderHasilGameplay();

            // Hanya hapus texture/sprite buatan runtime, bukan asset Inspector.
            for (int i = asetRuntime.Count - 1; i >= 0; i--)
                if (asetRuntime[i] != null) Destroy(asetRuntime[i]);
        }

        public void MulaiDemo()
        {
            MulaiDemoInternal(false);
        }

        private void MulaiDemoInternal(bool lanjutkanSuaraCountdown)
        {
            if (root == null) return;
            HentikanAudio(!lanjutkanSuaraCountdown);
            StopAllCoroutines();
            dijeda = false;
            menungguPercobaanUlang = false;
            TutupPauseDanCountdown();
            SembunyikanHasil();
            gameHeader.Tampilkan(true);
            SembunyikanPartikel();
            DeviceQuizSet quizSet = DeviceQuizSession.Current;
            if (quizSet != null)
            {
                if (quizSet.ModeId != "bubble-grab")
                {
                    DeviceDeliveryClient.ReportQuizFailure(
                        "Bubble Grab received a quiz set for a different game mode.");
                    return;
                }

                daftar = new BubbleGrabQuestion[quizSet.Questions.Length];
                for (int i = 0; i < quizSet.Questions.Length; i++)
                {
                    DeviceQuizQuestion question = quizSet.Questions[i];
                    daftar[i] = new BubbleGrabQuestion(
                        question.Text,
                        question.Answers[0],
                        question.Answers[1],
                        question.Answers[2],
                        question.Answers[3],
                        question.CorrectIndex,
                        question.Image,
                        question.TimeDuration,
                        question.AnswerImages);
                }
            }
            else
            {
                daftar = BubbleGrabDemoQuestions.BuatSoal();
            }

            if (daftar == null || daftar.Length == 0)
            {
                if (quizSet != null)
                    DeviceDeliveryClient.ReportQuizFailure("Bubble Grab received an empty quiz set.");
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
            if (quizSet != null) DeviceDeliveryClient.NotifyQuizReady();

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
            sisaWaktu = Mathf.Max(1f, q.TimeDuration);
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
                int answerIndex = urutanJawaban[i];
                teksBubble[i].text = q.Jawaban[answerIndex];
                Sprite answerImage = q.GambarJawaban == null
                    ? null
                    : q.GambarJawaban[answerIndex];
                gambarJawaban[i].sprite = answerImage;
                gambarJawaban[i].gameObject.SetActive(answerImage != null);
                RectTransform answerTextRect = teksBubble[i].rectTransform;
                answerTextRect.anchorMin = answerImage == null
                    ? new Vector2(.06f, .15f)
                    : new Vector2(.06f, .03f);
                answerTextRect.anchorMax = answerImage == null
                    ? new Vector2(.94f, .85f)
                    : new Vector2(.94f, .42f);
                answerTextRect.offsetMin = answerTextRect.offsetMax = Vector2.zero;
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

        // Untuk model 3D, ubah warna material Lit agar highlight asli tetap terlihat.
        // Sprite biasa hanya dipakai sebagai fallback jika mesh gagal disiapkan.
        private void AturWarnaBubble(int indeks, Color warna)
        {
            gambarBubble[indeks].color = warna;

            if (modelVisual != null && modelVisual.AturWarna(indeks, warna))
                return;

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

        private void AcakGerakBubble(int indeks, Rect area, float radiusMaksimum,
            float durasi, float dt)
        {
            // Tidak ada lane tetap: setiap bubble bebas muncul pada posisi X acak
            // di seluruh area permainan, baik kemunculan pertama maupun respawn.
            amplitudoGoyang[indeks] = Random.Range(0.012f, 0.026f);
            faseGoyang[indeks] = Random.Range(0f, Mathf.PI * 2f);
            frekuensiGoyang[indeks] = Random.Range(0.65f, 1.15f);
            faseUkuran[indeks] = Random.Range(0f, Mathf.PI * 2f);
            frekuensiUkuran[indeks] = Random.Range(0.7f, 1.2f);

            // Sisakan ruang untuk ukuran maksimum dan goyangan di tepi layar.
            float batas = radiusMaksimum / area.width +
                amplitudoGoyang[indeks] + 0.015f;
            float sebelumnya = pusatGerakBubble[indeks];
            float pilihan = 0.5f;
            float nilaiTerbaik = float.NegativeInfinity;

            // Pilih posisi acak pertama yang cukup jauh dari bubble lain.
            // Jika ruang sempit, gunakan kandidat acak dengan jarak terbaik.
            for (int usaha = 0; usaha < 32; usaha++)
            {
                float kandidat = Random.Range(batas, 1f - batas);
                // Usahakan respawn tidak mengulang posisi sebelumnya.
                float nilai = sebelumnya > 0f ?
                    Mathf.Abs(kandidat - sebelumnya) * area.width - area.width * 0.07f :
                    float.PositiveInfinity;

                for (int j = 0; j < JumlahBubble; j++)
                {
                    if (j == indeks || bubbleDihapus[j] || !bubbleTerlihat[j] ||
                        !bubbles[j].gameObject.activeSelf ||
                        umurBubble[j] < 0f || umurBubble[j] >= durasi)
                        continue;

                    // Perkirakan jarak minimum saat dua bubble turun bersamaan.
                    // Kurangi dt karena umur bubble diperbarui satu per satu.
                    float bedaUmur = Mathf.Max(0f,
                        Mathf.Abs(umurBubble[indeks] - umurBubble[j]) - dt);
                    float dy = bedaUmur / durasi *
                        (area.height + 2f * radiusMaksimum) * 0.84f;
                    float dx = Mathf.Max(0f,
                        Mathf.Abs(kandidat - pusatGerakBubble[j]) -
                        amplitudoGoyang[indeks] - amplitudoGoyang[j]) * area.width;
                    float jarak = Mathf.Sqrt(dx * dx + dy * dy);
                    nilai = Mathf.Min(nilai, jarak - 2f * radiusMaksimum -
                        area.width * 0.008f);
                }

                if (nilai > nilaiTerbaik || usaha == 0)
                {
                    pilihan = kandidat;
                    nilaiTerbaik = nilai;
                }
                if (nilai >= 0f) break;
            }

            pusatGerakBubble[indeks] = pilihan;
        }

        private void AcakJadwalMunculBubble()
        {
            // Setiap soal memiliki urutan bubble dan interval kemunculan yang acak.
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
            // Posisi awal dan akhir berada sepenuhnya di luar area pilihan,
            // termasuk ketika bubble sedang mengembang.
            float radiusMaksimum = lebar * (1f + VariasiUkuranBubble) * 0.5f;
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
                {
                    AcakWarnaBubble(i);
                    AcakGerakBubble(i, r, radiusMaksimum, durasi, dt);
                }

                if (bubbles[i].gameObject.activeSelf != tampil)
                    bubbles[i].gameObject.SetActive(tampil);
                if (!tampil) continue;

                RectTransform rt = gambarBubble[i].rectTransform;
                float t = Mathf.Clamp01(umurBubble[i] / durasi);
                float putaran = t * Mathf.PI * 2f;

                // Ukuran mengembang dan mengempis perlahan (+/- 4%).
                // Ukuran rect ikut berubah agar visual dan hit test tetap sama.
                float skala = 1f + VariasiUkuranBubble * Mathf.Sin(
                    faseUkuran[i] + putaran * frekuensiUkuran[i]);
                float diameter = lebar * skala;
                rt.sizeDelta = Vector2.one * diameter;

                // Gerakan melayang ke kiri dan kanan tanpa loncatan.
                float x = pusatGerakBubble[i] + amplitudoGoyang[i] * Mathf.Sin(
                    faseGoyang[i] + putaran * frekuensiGoyang[i]);
                float radius = diameter * 0.5f;
                float px = Mathf.Clamp(Mathf.Lerp(r.xMin, r.xMax, x),
                    r.xMin + radius, r.xMax - radius);

                // Sedikit variasi kecepatan vertikal, tetapi selalu turun.
                // t = 0 di atas dan t = 1 di bawah; durasi tetap sama.
                float progres = Mathf.Clamp01(t + 0.025f * Mathf.Sin(putaran));
                float py = Mathf.Lerp(r.yMax + radiusMaksimum,
                    r.yMin - radiusMaksimum, progres);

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
            const float pop = 0.40f;
            const float durasiMengembang = 0.075f;
            const float durasiRetak = 0.035f;
            if (indeks >= 0)
            {
                RectTransform rt = gambarBubble[indeks].rectTransform;
                Vector2 pusat = rt.anchoredPosition;
                float diameter = rt.sizeDelta.x;
                Color warnaAwal = gambarBubble[indeks].color;
                Color warnaFeedback = betul ? Benar : Salah;
                // Tanda benar/salah dipertahankan lewat warna halus, bukan
                // mengganti seluruh bubble menjadi merah/hijau pekat.
                Color warnaFilm = Color.Lerp(warnaAwal, warnaFeedback, .30f);
                warnaFilm.a = warnaAwal.a;

                // Percikan berasal dari tepi selaput bubble, bukan dari
                // satu titik di tengah. Bentuk, arah dan jangkauannya acak.
                float fase = Random.Range(0f, Mathf.PI * 2f);
                float sektor = Mathf.PI * 2f / partikel.Length;
                for (int i = 0; i < partikel.Length; i++)
                {
                    float sudut = fase + sektor * (i + Random.Range(-.45f, .45f));
                    Vector2 arah = new Vector2(Mathf.Cos(sudut), Mathf.Sin(sudut));
                    float ukuran = Mathf.Clamp(diameter * Random.Range(.028f, .075f), 5f, 28f);
                    Color warna = Color.Lerp(Color.white, warnaFeedback, Random.Range(.18f, .42f));
                    warna.a = Random.Range(.65f, .95f);
                    gerakPercikan[i] = new GerakPercikan
                    {
                        arah = arah,
                        radiusAwal = diameter * Random.Range(.45f, .53f),
                        jarakTerbang = diameter * Random.Range(.27f, .64f),
                        umur = Random.Range(.65f, 1f),
                        warna = warna
                    };

                    var p = partikel[i];
                    p.gameObject.SetActive(false);
                    p.rectTransform.sizeDelta = new Vector2(
                        ukuran * Random.Range(1f, 1.40f), ukuran);
                    p.rectTransform.localScale = Vector3.one;
                    p.rectTransform.localRotation = Quaternion.Euler(0f, 0f,
                        sudut * Mathf.Rad2Deg);
                    p.rectTransform.anchoredPosition = pusat + arah * gerakPercikan[i].radiusAwal;
                    p.color = warna;
                }

                float waktupop = 0f;
                while (waktupop < pop)
                {
                    // Pause juga membekukan selaput dan semua percikan.
                    if (dijeda)
                    {
                        yield return null;
                        continue;
                    }

                    if (waktupop < durasiMengembang)
                    {
                        // Gelembung mengembang cepat sebelum selaputnya pecah.
                        float k = waktupop / durasiMengembang;
                        float halus = k * k * (3f - 2f * k);
                        float skala = Mathf.Lerp(1f, 1.11f, halus);
                        rt.localScale = new Vector3(skala, skala, 1f);
                        kelompokBubble[indeks].alpha = 1f;
                        AturWarnaBubble(indeks, Color.Lerp(warnaAwal, warnaFilm, halus));
                    }
                    else
                    {
                        float sejakRetak = waktupop - durasiMengembang;
                        float t = Mathf.Clamp01(sejakRetak / (pop - durasiMengembang));

                        // Selaput hilang hampir seketika; tidak menggelembung
                        // besar seperti ledakan benda padat.
                        rt.localScale = new Vector3(1.11f, 1.11f, 1f);
                        kelompokBubble[indeks].alpha = 1f - Mathf.Clamp01(sejakRetak / durasiRetak);
                        if (sejakRetak >= durasiRetak && bubbles[indeks].gameObject.activeSelf)
                            bubbles[indeks].gameObject.SetActive(false);

                        for (int i = 0; i < partikel.Length; i++)
                        {
                            var p = partikel[i];
                            GerakPercikan gerak = gerakPercikan[i];
                            float u = Mathf.Clamp01(t / gerak.umur);
                            bool terlihat = u < 1f;
                            if (p.gameObject.activeSelf != terlihat)
                                p.gameObject.SetActive(terlihat);
                            if (!terlihat) continue;

                            // Kecepatan awal tinggi lalu melambat; sedikit
                            // gravitasi membuat tetesan bergerak turun.
                            float jarak = gerak.radiusAwal + gerak.jarakTerbang *
                                (1f - Mathf.Pow(1f - u, 2f));
                            Vector2 jatuh = Vector2.down * (diameter * .20f * t * t);
                            p.rectTransform.anchoredPosition = pusat + gerak.arah * jarak + jatuh;
                            p.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, .20f, u);
                            Color warna = gerak.warna;
                            warna.a *= Mathf.Pow(1f - u, 1.4f);
                            p.color = warna;
                        }
                    }

                    waktupop += Time.unscaledDeltaTime;
                    yield return null;
                }

                bubbles[indeks].gameObject.SetActive(false);
                rt.localScale = Vector3.one;
                kelompokBubble[indeks].alpha = 1f;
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
            dijeda = false;
            menungguPercobaanUlang = false;
            ResetGenggam();

            // Pertahankan feedback suara terakhir, hentikan musik permainan.
            if (musikSource != null) musikSource.Stop();
            if (countdownSource != null) countdownSource.Stop();
            TutupPauseDanCountdown();

            areaPilihan.gameObject.SetActive(false);
            cursor.gameObject.SetActive(false);
            feedback.transform.parent.gameObject.SetActive(false);
            SembunyikanPartikel();

            // Header hasil terpisah: tidak mengaktifkan CalibrationPanel.
            TampilkanHeaderHasilGameplay();
            if (headerHasilAktif != null)
                gameHeader.Tampilkan(false);
            else
            {
                // Cadangan jika referensi header gameplay belum diisi.
                gameHeader.Tampilkan(true);
                gameHeader.TampilkanSoal("Permainan Selesai", null, nomor + 1, daftar.Length);
                gameHeader.SetTimer(0f);
            }

            // GameResultUI menggunakan jumlah jawaban benar / total pertanyaan,
            // bukan jumlah percobaan atau skor dalam persen.
            int totalSoal = daftar != null ? daftar.Length : 0;
            hasilPanel.SetActive(true);
            hasilPanel.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            SesuaikanAreaPopupPause();
            hasilUI.Tampilkan(benar, totalSoal);
        }

        private void BuatResultPanel()
        {
            // Latar transparan dan area aman mengikuti popup Move and Jump.
            Image overlay = Gambar("ResultOverlay", root, Vector2.zero, Vector2.one, Color.clear);
            overlay.raycastTarget = true;
            hasilPanel = overlay.gameObject;

            areaPopupHasil = RectUI("AreaAmanWebcamHasil", overlay.rectTransform,
                new Vector2(.045f, BatasBawahHeader * .055f),
                new Vector2(.955f, BatasBawahHeader * .945f));
            areaPopupHasil.gameObject.AddComponent<RectMask2D>();

            hasilUI = new GameResultUI(
                areaPopupHasil,
                fontCountdownGameplay != null ? fontCountdownGameplay : font,
                KembaliMenu,
                MainLagiDariHasil
            );

            SembunyikanHasil();
        }

        private void TampilkanHeaderHasilGameplay()
        {
            // Gunakan GameObject header yang telah dikonfigurasi untuk
            // countdown gameplay: mode, font, dan area webcam sudah sama.
            if (!HeaderGameplayValid()) return;

            GameObject objHeader = headerCountdownGameplay.gameObject;
            var komponen = objHeader.GetComponent<GameResultHeaderUI>();
            if (komponen == null)
                komponen = objHeader.AddComponent<GameResultHeaderUI>();

            objHeader.SetActive(true);
            if (!komponen.enabled) komponen.enabled = true;
            headerHasilAktif = komponen;
            headerHasilAktif.Tampilkan();
        }

        private void SembunyikanHeaderHasilGameplay()
        {
            if (headerHasilAktif != null)
            {
                headerHasilAktif.Sembunyikan();
                headerHasilAktif.gameObject.SetActive(false);
            }
            headerHasilAktif = null;
        }

        private void SembunyikanHasil()
        {
            SembunyikanHeaderHasilGameplay();
            hasilUI?.Sembunyikan();
            if (hasilPanel != null) hasilPanel.SetActive(false);
        }

        private void MainLagiDariHasil()
        {
            if (status != Status.Selesai) return;

            HentikanAudio();
            StopAllCoroutines();
            SembunyikanHasil();

            // Sama seperti callback Main Lagi dari MoveAndJumpUI:
            // reload scene agar sesi dimulai dari kalibrasi kembali.
            string namaScene = gameObject.scene.name;
            if (Application.CanStreamedLevelBeLoaded(namaScene))
                SceneManager.LoadScene(namaScene);
            else
            {
                // Memungkinkan pengujian scene yang belum didaftarkan
                // pada Build Profiles tanpa membuat pemain terjebak.
                Debug.LogWarning("[KINIKO] Scene belum terdaftar; mengulang sesi tanpa reload.", this);
                MulaiDemo();
            }
        }

        // ---- UI runtime; tidak perlu membuat 4 GameObject bubble secara manual. ----
        private void BuatUI()
        {
            root = RectUI("BubbleGrabDemoUI", transform, Vector2.zero, Vector2.one);
            spriteKartu = BuatSpriteKartu();
            spriteBulat = BuatSpriteBulat(false);
            spriteBubble = bubbleSprite != null ? bubbleSprite : BuatSpriteBulat(true);

            modelVisual = gameObject.AddComponent<BubbleGrabModelVisual>();

            bool adaModel = modelVisual.SiapkanModel(
                ModelBubble, MaterialBubble, JumlahBubble);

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
                    modelVisual.Pasang(img, btn, i);
                }
                teksBubble[i] = Teks("Jawaban", img.transform,
                    new Vector2(.06f, .15f),
                    new Vector2(.94f, .85f), 52, Color.white);
                gambarJawaban[i] = Gambar("GambarJawaban", img.transform,
                    new Vector2(.20f, .46f), new Vector2(.80f, .96f), Color.white);
                gambarJawaban[i].preserveAspect = true;
                gambarJawaban[i].gameObject.SetActive(false);

                if (FontJawaban != null)
                {
                    teksBubble[i].font = FontJawaban;
                    teksBubble[i].fontSharedMaterial = FontJawaban.material;
                    teksBubble[i].fontStyle = FontStyles.Normal;
                    teksBubble[i].color = Color.white;
                }
            }

            // Sprite percikan dibangkitkan sekali; tidak perlu impor asset baru.
            Sprite spritePercikan = BuatSpritePercikan();
            for (int i = 0; i < JumlahPartikel; i++)
            {
                partikel[i] = Gambar($"PartikelPecah{i}", areaPilihan,
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f), Color.white, spritePercikan);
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

            BuatPausePanel();
            BuatResultPanel();
        }

        // Pause memakai komponen yang sama dengan Move and Jump. Jeda lokal
        // mempertahankan kamera, posisi bubble, timer, skor, dan coroutine feedback.
        private void BuatPausePanel()
        {
            // Overlay transparan seperti MoveAndJumpUI, sekaligus blok input
            // ke header selama popup atau countdown tampil.
            Image overlay = Gambar("MenuOverlay", root, Vector2.zero, Vector2.one,
                Color.clear);
            overlay.raycastTarget = true;
            pausePanel = overlay.gameObject;

            areaPopupPause = RectUI("AreaAmanWebcamPause", overlay.rectTransform,
                new Vector2(.045f, BatasBawahHeader * .055f),
                new Vector2(.955f, BatasBawahHeader * .945f));
            areaPopupPause.gameObject.AddComponent<RectMask2D>();

            var pauseUI = new GamePauseUI(
                areaPopupPause,
                fontCountdownGameplay != null ? fontCountdownGameplay : font,
                gameHeader.RoundedSprite,
                WarnaBiruPause,
                WarnaTeksPause,
                KembaliMenu,
                Lanjutkan,
                BukaKonfirmasiUlang
            );
            menuPause = pauseUI.Root;

            menuKonfirmasi = KotakPopupPause("KonfirmasiUlang", areaPopupPause,
                new Vector2(.27f, .30f), new Vector2(.73f, .70f),
                Color.white).rectTransform;

            TeksPopupPause("Judul", menuKonfirmasi,
                "Ulangi permainan dari awal?",
                new Vector2(.07f, .48f), new Vector2(.93f, .92f),
                43, WarnaTeksPause);

            TombolPopupPause("Batal", menuKonfirmasi,
                new Vector2(.07f, .12f), new Vector2(.48f, .40f),
                new Color32(135, 145, 155, 255), BatalUlang);
            TombolPopupPause("Ulangi", menuKonfirmasi,
                new Vector2(.52f, .12f), new Vector2(.93f, .40f),
                WarnaBiruPause, UlangiPermainan);

            teksCountdownGameplay = TeksPopupPause("Countdown", areaPopupPause, "",
                new Vector2(.38f, .35f), new Vector2(.62f, .65f),
                165, Color.white);

            // Underlay dan ukuran angka sama dengan MoveAndJumpUI.
            if (teksCountdownGameplay.fontSharedMaterial != null)
            {
                materialCountdownGameplay = new Material(teksCountdownGameplay.fontSharedMaterial);
                teksCountdownGameplay.fontSharedMaterial = materialCountdownGameplay;
                if (materialCountdownGameplay.HasProperty("_UnderlayColor"))
                {
                    materialCountdownGameplay.EnableKeyword("UNDERLAY_ON");
                    materialCountdownGameplay.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, .8f));
                    materialCountdownGameplay.SetFloat("_UnderlayOffsetX", .7f);
                    materialCountdownGameplay.SetFloat("_UnderlayOffsetY", -.7f);
                    materialCountdownGameplay.SetFloat("_UnderlayDilate", .2f);
                    materialCountdownGameplay.SetFloat("_UnderlaySoftness", .15f);
                    teksCountdownGameplay.UpdateMeshPadding();
                }
            }

            TutupPauseDanCountdown();
        }

        private Image KotakPopupPause(string nama, Transform parent, Vector2 min,
            Vector2 max, Color warna)
        {
            Image img = Gambar(nama, parent, min, max, warna, gameHeader.RoundedSprite);
            if (img.sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        private TMP_Text TeksPopupPause(string nama, Transform parent, string isi,
            Vector2 min, Vector2 max, float ukuran, Color warna)
        {
            TMP_Text t = Teks(nama, parent, min, max, ukuran, warna);
            if (fontCountdownGameplay != null) t.font = fontCountdownGameplay;
            t.fontStyle = FontStyles.Normal;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.text = isi;
            return t;
        }

        private void TombolPopupPause(string nama, Transform parent, Vector2 min,
            Vector2 max, Color warna, UnityEngine.Events.UnityAction aksi)
        {
            Image img = KotakPopupPause(nama, parent, min, max, warna);
            img.raycastTarget = true;
            Button button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(aksi);
            TeksPopupPause("Label", img.rectTransform, nama,
                new Vector2(.04f, .04f), new Vector2(.96f, .96f), 38, Color.white);
        }

        private void BukaPause()
        {
            if (dijeda || sedangCountdownGameplay ||
                (status != Status.Bermain && status != Status.Feedback))
                return;

            dijeda = true;
            if (musikSource != null) musikSource.Pause();
            if (efekSource != null) efekSource.Pause();
            ResetGenggam();
            cursor.gameObject.SetActive(false);

            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
            menuPause.gameObject.SetActive(true);
            menuKonfirmasi.gameObject.SetActive(false);
            teksCountdownGameplay.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
            SesuaikanAreaPopupPause();
        }

        private void BukaKonfirmasiUlang()
        {
            if (!dijeda || sedangCountdownGameplay) return;
            menuPause.gameObject.SetActive(false);
            menuKonfirmasi.gameObject.SetActive(true);
        }

        private void BatalUlang()
        {
            if (!dijeda || sedangCountdownGameplay) return;
            menuKonfirmasi.gameObject.SetActive(false);
            menuPause.gameObject.SetActive(true);
        }

        private void Lanjutkan()
        {
            if (!dijeda || sedangCountdownGameplay) return;
            StartCoroutine(CountdownSetelahPause(false));
        }

        private void UlangiPermainan()
        {
            if (!dijeda || sedangCountdownGameplay) return;

            // Hapus pekerjaan feedback lama sebelum mengulang sesi.
            // Belum memulai timer, soal, atau musik pada tiga detik berikutnya.
            StopAllCoroutines();
            HentikanAudio();
            status = Status.BelumMulai;
            menungguPercobaanUlang = false;
            areaPilihan.gameObject.SetActive(false);
            feedback.transform.parent.gameObject.SetActive(false);
            SembunyikanPartikel();
            StartCoroutine(CountdownSetelahPause(true));
        }

        private IEnumerator CountdownSetelahPause(bool ulangi)
        {
            sedangCountdownGameplay = true;
            // Jangan melepas dijeda saat countdown. Coroutine pecah/feedback
            // serta Update tetap tertahan sampai hitung mundur selesai.
            dijeda = true;
            ResetGenggam();
            cursor.gameObject.SetActive(false);
            menuPause.gameObject.SetActive(false);
            menuKonfirmasi.gameObject.SetActive(false);
            pausePanel.SetActive(true);
            pausePanel.transform.SetAsLastSibling();

            teksCountdownGameplay.text = "3";
            teksCountdownGameplay.gameObject.SetActive(true);
            teksCountdownGameplay.transform.SetAsLastSibling();
            TampilkanHeaderCountdownGameplay();
            if (headerCountdownAktif != null || ulangi)
                gameHeader.Tampilkan(false);

            Canvas.ForceUpdateCanvases();
            SesuaikanAreaPopupPause();
            BunyikanCountdownGameplay();

            // Waktu nyata: tidak mengubah Time.timeScale atau kamera.
            float selesaiPada = Time.unscaledTime + 3f;
            while (Time.unscaledTime < selesaiPada)
            {
                teksCountdownGameplay.text =
                    Mathf.Clamp(Mathf.CeilToInt(selesaiPada - Time.unscaledTime), 1, 3).ToString();
                yield return null;
            }

            TutupPauseDanCountdown();
            if (ulangi)
            {
                // Memulai soal pertama dengan 5 nyawa, skor 0, dan timer 60.
                MulaiDemoInternal(true);
                yield break;
            }

            // Resume mempertahankan posisi, soal, timer, skor, dan status
            // feedback termasuk bubble salah yang sudah dihapus.
            ResetGenggam();
            lock (handLock) frameTerakhir = handTerbaru.sequence;
            gameHeader.Tampilkan(true);
            dijeda = false;
            if (musikSource != null) musikSource.UnPause();
            if (efekSource != null) efekSource.UnPause();
        }

        private bool HeaderGameplayValid()
        {
            if (headerCountdownGameplay == null) return false;

            // Header ini harus sejajar dengan CalibrationPanel, bukan berada
            // di dalamnya atau pada induk GameplayPanel.
            if (headerCountdownGameplay.GetComponentInParent<BubbleGrabCalibration>(true) != null ||
                transform.IsChildOf(headerCountdownGameplay.transform) ||
                headerCountdownGameplay.transform.IsChildOf(transform))
            {
                Debug.LogWarning("[KINIKO] Header Countdown Gameplay harus berada di GameObject terpisah dari CalibrationPanel dan GameplayPanel.", this);
                return false;
            }
            return true;
        }

        private void TampilkanHeaderCountdownGameplay()
        {
            if (!HeaderGameplayValid()) return;

            headerCountdownAktif = headerCountdownGameplay;
            headerCountdownAktif.gameObject.SetActive(true);
            var headerDasar = headerCountdownAktif.GetComponent<CalibrationHeaderUI>();
            if (headerDasar != null)
                headerDasar.AturMode(CalibrationHeaderUI.ModeKalibrasi.BubbleGrab);
            headerCountdownAktif.Tampilkan();
        }

        private void SembunyikanHeaderCountdownGameplay()
        {
            if (headerCountdownAktif != null)
            {
                headerCountdownAktif.Sembunyikan();
                headerCountdownAktif.gameObject.SetActive(false);
            }
            headerCountdownAktif = null;
        }

        private void TutupPauseDanCountdown()
        {
            sedangCountdownGameplay = false;
            SembunyikanHeaderCountdownGameplay();
            if (menuPause != null) menuPause.gameObject.SetActive(false);
            if (menuKonfirmasi != null) menuKonfirmasi.gameObject.SetActive(false);
            if (teksCountdownGameplay != null)
                teksCountdownGameplay.gameObject.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        private void LateUpdate()
        {
            if ((pausePanel != null && pausePanel.activeInHierarchy) ||
                (hasilPanel != null && hasilPanel.activeInHierarchy))
                SesuaikanAreaPopupPause();
        }

        // Posisi popup dan angka mengikuti safe area dan area webcam,
        // bukan ukuran perangkat tertentu. Area gameplay lama tidak diubah.
        private void SesuaikanAreaPopupPause()
        {
            if (areaPopupPause == null || root == null ||
                Screen.width < 2 || Screen.height < 2) return;

            Rect layar = new Rect(0, 0, Screen.width, Screen.height);
            Rect batasBawahHeader = new Rect(0, 0, Screen.width,
                Screen.height * BatasBawahHeader);
            Rect area = IrisanPopup(IrisanPopup(layar, Screen.safeArea), batasBawahHeader);

            if (areaWebcamPopup != null && areaWebcamPopup.gameObject.activeInHierarchy)
            {
                areaWebcamPopup.GetWorldCorners(sudutPopupPause);
                Camera kamera = KameraUI(areaWebcamPopup);
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                foreach (Vector3 sudut in sudutPopupPause)
                {
                    Vector2 titik = RectTransformUtility.WorldToScreenPoint(kamera, sudut);
                    min = Vector2.Min(min, titik);
                    max = Vector2.Max(max, titik);
                }

                Rect webcam = IrisanPopup(area, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
                if (webcam.width > 2 && webcam.height > 2)
                    area = webcam;
            }

            if (area.width <= 2 || area.height <= 2) return;
            Vector2 margin = new Vector2(area.width * .045f, area.height * .055f);
            Camera cam = KameraUI(root);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                    area.min + margin, cam, out Vector2 bawah) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                    area.max - margin, cam, out Vector2 atas)) return;

            Rect r = root.rect;
            if (r.width <= 0 || r.height <= 0) return;
            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01((bawah.x - r.xMin) / r.width),
                Mathf.Clamp01((bawah.y - r.yMin) / r.height));
            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01((atas.x - r.xMin) / r.width),
                Mathf.Clamp01((atas.y - r.yMin) / r.height));
            if (anchorMax.x <= anchorMin.x || anchorMax.y <= anchorMin.y) return;

            AturAnchorPopup(areaPopupPause, anchorMin, anchorMax);
            AturAnchorPopup(areaPopupHasil, anchorMin, anchorMax);
        }

        private static void AturAnchorPopup(RectTransform area, Vector2 min, Vector2 max)
        {
            if (area == null) return;
            if (area.anchorMin == min && area.anchorMax == max) return;
            area.anchorMin = min;
            area.anchorMax = max;
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;
        }

        private static Rect IrisanPopup(Rect a, Rect b)
        {
            float x = Mathf.Max(a.xMin, b.xMin);
            float y = Mathf.Max(a.yMin, b.yMin);
            return new Rect(x, y,
                Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - x),
                Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - y));
        }

        private void KembaliMenu()
        {
            // Stop feedback/countdown sebelum scene berpindah.
            StopAllCoroutines();
            HentikanAudio();
            status = Status.Selesai;
            TutupPauseDanCountdown();
            SembunyikanHasil();
            Kiniko.UI.MainMenuController.ReturnToModeSelect();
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

        // Tetesan air semi-transparan dengan tepian dan kilau kecil.
        // Menggunakan helper asetRuntime agar tekstur dan sprite dibersihkan
        // otomatis saat scene berganti.
        private Sprite BuatSpritePercikan()
        {
            const int n = 64;
            Texture2D tex = Tekstur(n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = new Vector2((x + .5f) / n * 2f - 1f,
                        (y + .5f) / n * 2f - 1f);
                    float d = p.magnitude;
                    float batas = Mathf.Clamp01((.98f - d) * n * .5f);
                    float tepi = Mathf.Exp(-Mathf.Pow((d - .80f) / .15f, 2f));
                    float kilau = Mathf.Exp(-new Vector2(
                        p.x + .32f, p.y - .36f).sqrMagnitude / .065f);
                    float alpha = batas * Mathf.Clamp01(.23f + .52f * tepi + .65f * kilau);
                    float terang = Mathf.Clamp01(.78f + .22f * tepi + .25f * kilau);
                    tex.SetPixel(x, y, new Color(terang, terang, terang, alpha));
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