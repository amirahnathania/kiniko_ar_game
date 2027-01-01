using Mediapipe.Tasks.Vision.PoseLandmarker;
using Kiniko.Device;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kiniko.Gameplay
{
    public class MoveAndJumpDemo : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private RectTransform kotakCek;
        [SerializeField] private MoveAndJumpUI ui;
        [SerializeField] private Sprite gambarHidung;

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

        [Header("Musik Latar")]
        [SerializeField] private AudioClip musikLatar;
        [SerializeField, Range(0f, 1f)] private float volumeMusik = 0.15f;
        private AudioSource pemutarMusik;

        [Header("Suara Countdown")]
        [SerializeField] private AudioClip suaraCountdown;
        [SerializeField, Range(0f, 1f)] private float volumeCountdown = 0.8f;
        private AudioSource pemutarCountdown;

        [Header("Suara Lompat")]
        [SerializeField] private AudioClip suaraLompat;
        [SerializeField] private float ambangLompat = 0.04f; // makin kecil, makin peka
        [SerializeField, Range(0f, 1f)] private float volumeLompat = 0.45f;
        [SerializeField] private float kecepatanSuaraLompat = 1.3f;

        [SerializeField] private float durasiSuaraLompat = 0.3f; // setelah ini giliran suara benar/salah
        private AudioSource pemutarLompat;
        private float lantaiKiri, lantaiKanan, lantaiKepala, mulaiMelayang, lompatTerakhir;
        private int hitungNaik;
        private long frameTerakhir;
        private readonly System.Collections.Generic.Queue<(float waktu, PoseFrame pose)> riwayat =
            new System.Collections.Generic.Queue<(float waktu, PoseFrame pose)>();
        private bool punyaLantai, sedangMelayang;

        private enum State { BelumMulai, Countdown, Bermain, Feedback, Jeda, Selesai }
        private State state = State.BelumMulai;
        private State sebelumJeda;
        private MoveAndJumpQuestion[] daftar, dataAsli;
        private int nomor, nyawa, benar, pilihan = -1, jawabanBenar;
        private float sisaWaktu, sisaTahap, posisiTengah, kakiAwal, sisaFeedbackJeda;
        private bool punyaKakiAwal, siapLompat, lanjutCountdown;
        private int simulasiPosisi;
        private float abaikanPoseSampai;

        // Data ditulis dari callback MediaPipe (bisa berjalan di thread lain)
        // dan dibaca oleh Update pada main thread Unity.
        private struct PoseFrame
        {
            public bool valid;
            public float bodyX, headX, crownY, feetY, aspect, kiriY, kananY;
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
            frame.kiriY = img[27].y;
            frame.kananY = img[28].y;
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

        // Event pada CalibrationButton tetap memanggil method lama ini.
        public void MulaiDemo()
        {
            DeviceQuizSet quizSet = DeviceQuizSession.Current;
            if (quizSet == null)
            {
                MulaiDenganSoal(MoveAndJumpDemoQuestions.BuatSoal(gambarHidung));
                return;
            }

            if (quizSet.ModeId != "move-jump")
            {
                DeviceDeliveryClient.ReportQuizFailure(
                    "Move & Jump received a quiz set for a different game mode.");
                return;
            }

            var questions = new MoveAndJumpQuestion[quizSet.Questions.Length];
            for (int i = 0; i < quizSet.Questions.Length; i++)
            {
                DeviceQuizQuestion question = quizSet.Questions[i];
                questions[i] = new MoveAndJumpQuestion(
                    question.Text,
                    question.Answers[0],
                    question.Answers[1],
                    question.CorrectIndex,
                    question.Image,
                    question.TimeDuration,
                    question.AnswerImages[0],
                    question.AnswerImages[1]);
            }

            MulaiDenganSoal(questions);
            if (state == State.BelumMulai)
                DeviceDeliveryClient.ReportQuizFailure(
                    "Move & Jump could not start because the received quiz data is invalid.");
            else
                DeviceDeliveryClient.NotifyQuizReady();
        }

        // Dipanggil setelah kalibrasi selesai; gunakan soal website jika ada.
        public void MulaiDenganSoal(MoveAndJumpQuestion[] soal)
        {
            if (state != State.BelumMulai) return;
            if (kotakCek == null)
            {
                Debug.LogError("Move & Jump: isi Kotak Cek di Inspector.");
                return;
            }
            if (ui == null) ui = GetComponent<MoveAndJumpUI>();
            if (ui == null)
            {
                Debug.LogError("Move & Jump: pasang MoveAndJumpUI pada GameObject DemoMoveAndJump.");
                return;
            }
            if (soal == null || soal.Length == 0 || soal.Length > 15)
            {
                Debug.LogError("Move & Jump: jumlah soal harus 1 sampai 15.");
                return;
            }
            foreach (var q in soal)
            {
                if (q == null ||
                    (string.IsNullOrWhiteSpace(q.Pertanyaan) && q.Gambar == null) ||
                    (string.IsNullOrWhiteSpace(q.Jawaban1) && q.GambarJawaban1 == null) ||
                    (string.IsNullOrWhiteSpace(q.Jawaban2) && q.GambarJawaban2 == null) ||
                    q.IndeksBenar < 0 || q.IndeksBenar > 1)
                {
                    Debug.LogError("Move & Jump: data soal atau jawaban tidak valid.");
                    return;
                }
            }

            if (!ui.Siapkan(kotakCek, Mathf.Clamp(nyawaAwal,1,15),
                Jeda, Lanjutkan, UlangiPermainan, KembaliKeMenu)) return;

            dataAsli = (MoveAndJumpQuestion[])soal.Clone();
            MulaiSesi();
        }

        private void MulaiSesi()
        {
            daftar = (MoveAndJumpQuestion[])dataAsli.Clone();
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

            var animasi = GetComponent<AnimasiKotak>();
            if (animasi != null) animasi.Berhenti();

            if (pemutarMusik != null) pemutarMusik.Stop(); // mulai dari awal lagi

            nomor = benar = 0;
            nyawa = Mathf.Clamp(nyawaAwal,1,15);
            posisiTengah = kotakCek.anchorMin.x;
            punyaKakiAwal = AmbilPose(out PoseFrame awal);
            if (punyaKakiAwal) kakiAwal = awal.feetY;
            pilihan = -1;
            siapLompat = false;
            abaikanPoseSampai = 0f;
            ui.TampilkanPause(false);
            ui.TampilkanGameplay(false);
            ui.SetNyawa(nyawa);
            ui.SetTimer(waktuPerSoal);
            ui.SetPilihan(-1);
            ui.SetCountdown(3);
            lanjutCountdown = false;
            sisaTahap = 3f;
            state = State.Countdown;
            BunyikanCountdown();
        }

        // Bunyi hanya untuk lompatan sungguhan: kedua kaki dan kepala naik,
        // cepat, tidak sedang bergeser, dan terbaca di dua frame berturut-turut.
        private void CekSuaraLompat()
        {
            if (suaraLompat == null || state == State.Jeda || state == State.Feedback) return;
            if (!AmbilPose(out PoseFrame pose)) { punyaLantai = false; return; }
            if (pose.timestamp == frameTerakhir) return; // hanya proses data baru
            frameTerakhir = pose.timestamp;

            float sekarang = Time.unscaledTime;
            riwayat.Enqueue((sekarang, pose));
            while (riwayat.Count > 1 && sekarang - riwayat.Peek().waktu > 0.35f) riwayat.Dequeue();
            PoseFrame dulu = riwayat.Peek().pose;

            if (!punyaLantai)
            {
                lantaiKiri = pose.kiriY;
                lantaiKanan = pose.kananY;
                lantaiKepala = pose.crownY;
                punyaLantai = true;
                sedangMelayang = false;
                hitungNaik = 0;
                return;
            }

            // y layar makin kecil = makin ke atas
            float ambang = ambangLompat * (pose.feetY - pose.crownY);
            float naikKiri = lantaiKiri - pose.kiriY;
            float naikKanan = lantaiKanan - pose.kananY;
            float naikKepala = lantaiKepala - pose.crownY;

            bool terangkat = naikKiri > ambang && naikKanan > ambang && naikKepala > ambang;
            bool cepat = dulu.crownY - pose.crownY > ambang * 0.7f;
            bool diam = Mathf.Abs(pose.bodyX - dulu.bodyX) < 0.04f;

            if (sedangMelayang)
            {
                if (naikKiri < ambang * 0.5f || naikKanan < ambang * 0.5f) sedangMelayang = false;
                else if (sekarang - mulaiMelayang > 1.2f) punyaLantai = false; // bukan lompat
            }
            else if (terangkat && diam && (cepat || hitungNaik > 0))
            {
                if (++hitungNaik < 2) return;
                sedangMelayang = true;
                mulaiMelayang = sekarang;
                hitungNaik = 0;
                if (sekarang - lompatTerakhir > 0.6f) BunyikanLompat();
            }
            else
            {
                // posisi berdiri mengikuti
                hitungNaik = 0;
                lantaiKiri = Mathf.Lerp(lantaiKiri, pose.kiriY, 0.15f);
                lantaiKanan = Mathf.Lerp(lantaiKanan, pose.kananY, 0.15f);
                lantaiKepala = Mathf.Lerp(lantaiKepala, pose.crownY, 0.15f);
            }
        }

        private void BunyikanCountdown()
        {
            if (suaraCountdown == null) return;

            if (pemutarCountdown == null)
            {
                pemutarCountdown = gameObject.AddComponent<AudioSource>();
                pemutarCountdown.playOnAwake = false;
                pemutarCountdown.spatialBlend = 0f;
                pemutarCountdown.loop = false;
            }

            pemutarCountdown.Stop();
            pemutarCountdown.clip = suaraCountdown;
            pemutarCountdown.volume = volumeCountdown;
            pemutarCountdown.Play();
        }

        private void BunyikanLompat()
        {
            if (pemutarLompat == null)
            {
                pemutarLompat = gameObject.AddComponent<AudioSource>();
                pemutarLompat.playOnAwake = false;
                pemutarLompat.spatialBlend = 0f;
            }
            lompatTerakhir = Time.unscaledTime;
            pemutarLompat.clip = suaraLompat;
            pemutarLompat.volume = volumeLompat;
            pemutarLompat.pitch = kecepatanSuaraLompat;
            pemutarLompat.time = Mathf.Min(0.14f, suaraLompat.length * 0.5f); // lewati hening di awal
            pemutarLompat.Play();
        }

        // Musik menyala selama sesi, berhenti sementara saat jeda.
        private void AturMusik()
        {
            if (musikLatar == null) return;
            bool main = state == State.Bermain || state == State.Feedback;
            if (pemutarMusik == null)
            {
                if (!main) return;
                pemutarMusik = gameObject.AddComponent<AudioSource>();
                pemutarMusik.playOnAwake = false;
                pemutarMusik.spatialBlend = 0f;
                pemutarMusik.loop = true;
                pemutarMusik.clip = musikLatar;
            }
            pemutarMusik.volume = volumeMusik;

            if (main && !pemutarMusik.isPlaying) pemutarMusik.Play();
            else if (state == State.Jeda) pemutarMusik.Pause();
            else if (state == State.Selesai) pemutarMusik.Stop();
        }

        // Kecilkan lalu matikan suara lompat tepat sebelum giliran suara berikutnya.
        private void RedamSuaraLompat()
        {
            if (pemutarLompat == null || !pemutarLompat.isPlaying) return;
            float sisa = lompatTerakhir + durasiSuaraLompat - Time.unscaledTime;
            if (sisa <= 0f) pemutarLompat.Stop();
            else pemutarLompat.volume = volumeLompat * Mathf.Clamp01(sisa / 0.08f);
        }

        private void Update()
        {
            RedamSuaraLompat();
            CekSuaraLompat();
            AturMusik();

            if (state == State.Countdown)
            {
                sisaTahap -= Time.unscaledDeltaTime;
                ui.SetCountdown(Mathf.Max(1, Mathf.CeilToInt(sisaTahap)));
                if (sisaTahap <= 0f)
                {
                    ui.SetCountdown(0);
                    ui.TampilkanGameplay(true);
                    if (lanjutCountdown)
                    {
                        state = sebelumJeda;
                        if (state == State.Feedback) sisaTahap = sisaFeedbackJeda;
                        lanjutCountdown = false;
                    }
                    else
                    {
                        if (AmbilPose(out PoseFrame awal))
                        {
                            kakiAwal = awal.feetY;
                            punyaKakiAwal = true;
                        }
                        TampilkanSoal();
                    }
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

            // Termasuk ketika Jeda: timer berhenti dan jawaban tidak diproses.
            if (state != State.Bermain) return;

            sisaWaktu -= Time.unscaledDeltaTime;
            ui.SetTimer(sisaWaktu);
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
                ui.SetInfo("Berdiri di area kamera agar seluruh tubuh terlihat.");
            }
        }

        private void TampilkanSoal()
        {
            state = State.Bermain;
            pilihan = -1;
            siapLompat = false;
            sisaWaktu = Mathf.Max(1f, daftar[nomor].TimeDuration);
            simulasiPosisi = 0;
            var q = daftar[nomor];
            bool tukar = Random.Range(0, 2) == 1;
            string kiri = tukar ? q.Jawaban2 : q.Jawaban1;
            string kanan = tukar ? q.Jawaban1 : q.Jawaban2;
            Sprite gambarKiri = tukar ? q.GambarJawaban2 : q.GambarJawaban1;
            Sprite gambarKanan = tukar ? q.GambarJawaban1 : q.GambarJawaban2;
            jawabanBenar = tukar ? 1 - q.IndeksBenar : q.IndeksBenar;
            ui.TampilkanSoal(q.Pertanyaan, q.Gambar, nomor + 1, daftar.Length,
                kiri, kanan, gambarKiri, gambarKanan);
            ui.SetNyawa(nyawa);
            ui.SetTimer(sisaWaktu);
            ui.SetInfo("Geser ke kiri atau kanan untuk memilih jawaban.");
        }

        private void ProsesPose(PoseFrame pose)
        {
            var induk = kotakCek.parent as RectTransform;
            if (induk == null || induk.rect.width <= 0f || induk.rect.height <= 0f) return;

            // Gunakan konversi yang sama dengan kalibrasi: posisi webcam
            // sebenarnya, bukan posisi kamera yang diasumsikan memenuhi layar.
            var kalibrasi = HeightCalibration.Instance;
            if (kalibrasi == null ||
                !kalibrasi.CobaKoordinatWebcam(pose.bodyX, .5f, out Vector2 badan) ||
                !kalibrasi.CobaKoordinatWebcam(pose.headX, pose.crownY, out Vector2 kepala) ||
                !kalibrasi.CobaKoordinatWebcam(0f, 0f, out Vector2 kiriAtas) ||
                !kalibrasi.CobaKoordinatWebcam(1f, 1f, out Vector2 kananBawah))
            {
                siapLompat = false;
                ui.SetInfo("Menunggu area webcam.");
                return;
            }

            // Pertahankan ambang gerakan relatif terhadap gambar kamera.
            // Nilai Inspector tidak berubah meskipun area kamera lebih kecil.
            float faktorLama = induk.rect.height * pose.aspect / induk.rect.width;
            float skalaX = Mathf.Abs(kananBawah.x - kiriAtas.x) / Mathf.Max(.001f, faktorLama);
            float skalaY = Mathf.Abs(kananBawah.y - kiriAtas.y);
            if (skalaX <= .001f || skalaY <= .001f) return;

            float headX = kepala.x;
            float headY = kepala.y;
            float geser = badan.x - posisiTengah;
            float batasGeserAktual = batasGeser * skalaX;
            float zonaTengahAktual = zonaTengah * skalaX;
            float toleransiY = toleransiKotak * skalaY;

            if (pose.bodyX <= 0.30f) // tengah badan sudah masuk bubble kiri
            {
                Pilih(0);
                siapLompat = false;
                return;
            }
            if (pose.bodyX >= 0.70f) // tengah badan sudah masuk bubble kanan
            {
                Pilih(1);
                siapLompat = false;
                return;
            }

            bool tengah = Mathf.Abs(geser) <= zonaTengahAktual;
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
                ui.SetInfo("Geser ke kiri atau kanan untuk memilih jawaban.");
                return;
            }

            ui.SetInfo("Lompat ringan untuk menyentuh Kotak Cek.");
            float batasY = kotakCek.anchorMin.y;
            // Harus kembali ke bawah kotak dahulu, tidak menghitung kontak terus-menerus.
            if (headY < batasY - Mathf.Max(0.035f * skalaY, toleransiY) &&
                Mathf.Abs(kakiAwal - pose.feetY) < minimalKakiTerangkat)
                siapLompat = true;

            float lebarKotak = Mathf.Max(0.045f * skalaX, kotakCek.rect.width / induk.rect.width / 2f);
            bool kena = headY >= batasY - toleransiY &&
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
                ui.SetPilihan(pilihan);
            }
            ui.SetInfo("Kembali ke tengah, lalu konfirmasi pada Kotak Cek.");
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
                ui.SetInfo("Di tengah. Tekan Space untuk simulasi konfirmasi.");
            }
            if (cek && simulasiPosisi == 0 && pilihan >= 0) NilaiJawaban(false);
            return true;
        }

        private void NilaiJawaban(bool waktuHabis)
        {
            if (state != State.Bermain) return;
            state = State.Feedback;
            sisaTahap = 1.9f; // jeda suara lompat + animasi 1,5 detik
            bool betul = !waktuHabis && pilihan == jawabanBenar;
            if (betul) benar++;
            else nyawa--;
            ui.SetNyawa(nyawa);
            ui.SetFeedback(betul,waktuHabis);
            if (!waktuHabis) MainkanAnimasi(betul);
        }

        private void MainkanAnimasi(bool betul)
        {
            var animasi = GetComponent<AnimasiKotak>();
            if (animasi == null) return;

            // Selalu ada suara lompat dulu, baru suara benar/salah.
            if (suaraLompat != null && Time.unscaledTime - lompatTerakhir > 0.8f) BunyikanLompat();
            float jeda = suaraLompat == null
                ? 0f : Mathf.Max(0f, lompatTerakhir + durasiSuaraLompat - Time.unscaledTime);

            float batasY = kotakCek.anchorMin.y;
            animasi.Mainkan(kotakCek, betul, () =>
            {
                // seberapa jauh kepala melewati bagian bawah kotak
                var kalibrasi = HeightCalibration.Instance;
                if (kalibrasi != null && AmbilPose(out PoseFrame pose) &&
                    kalibrasi.CobaKoordinatWebcam(pose.headX, pose.crownY, out Vector2 kepala))
                    return kepala.y - batasY;
                return 0f;
            }, jeda);
        }

        private void Jeda()
        {
            if (state != State.Bermain && state != State.Feedback) return;
            sebelumJeda = state;
            sisaFeedbackJeda = sisaTahap;
            siapLompat = false;
            state = State.Jeda;
            ui.TampilkanPause(true);
        }

        private void Lanjutkan()
        {
            if (state != State.Jeda) return;
            ui.TampilkanPause(false);
            ui.SetCountdown(3);
            lanjutCountdown = true;
            sisaTahap = 3f;
            state = State.Countdown;
            BunyikanCountdown();
        }

        private void UlangiPermainan()
        {
            if (state != State.Jeda) return;
            MulaiSesi();
        }

        private void KembaliKeMenu()
        {
            Kiniko.UI.MainMenuController.ReturnToModeSelect();
        }
        private void Akhiri()
        {
            state = State.Selesai;
            kotakCek.gameObject.SetActive(false);
            ui.TampilkanHasil(benar, daftar.Length);
        }
    }
}