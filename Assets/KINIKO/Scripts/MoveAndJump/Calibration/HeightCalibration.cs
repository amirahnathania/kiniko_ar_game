using System.Collections.Generic;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using UnityEngine;

namespace Kiniko.Gameplay
{
    public class HeightCalibration : MonoBehaviour
    {
        [SerializeField] private RectTransform kotakCek;
        [SerializeField] private RectTransform areaWebcam; // Annotatable Screen
        [SerializeField] private float cameraAspect = 16f / 9f;
        [SerializeField] private float jarakMeter = 0.25f;       // 25 cm di atas kepala
        [SerializeField] private float hidungKePuncak = 0.13f;   // hidung ke ubun-ubun
        [SerializeField] private int jumlahSampel = 30;
        [SerializeField] private bool balikX = false;            // centang kalau kiri-kanan terbalik


        [Header("Suara")]
        [SerializeField] private AudioClip suaraBerhasil;
        [SerializeField, Range(0f, 1f)] private float volumeSuara = 0.8f;
        private AudioSource pemutar;

        public bool Selesai { get; private set; }
        public static HeightCalibration Instance;

        private readonly object kunci = new object();
        private readonly List<float> target = new List<float>();
        private readonly List<float> targetX = new List<float>();
        private Vector2 sampel;           // x = kiri-kanan, y = tinggi
        private bool adaSampel;
        private volatile string status = "Belum ada data kamera";

        private float hasil;              // tinggi hasil kalibrasi
        private float terakhirTerlihat;
        private float mulaiBeda = -1f;
        private readonly Vector3[] sudutLayar = new Vector3[4];

        private void Awake() { Instance = this; kotakCek.gameObject.SetActive(false); }

        public void TerimaPose(PoseLandmarkerResult result)
        {
            MoveAndJumpDemo.TerimaPoseDemo(
                result, cameraAspect, hidungKePuncak, balikX
            );

            if (result.poseLandmarks == null || result.poseLandmarks.Count == 0 ||
                result.poseWorldLandmarks == null || result.poseWorldLandmarks.Count == 0)
            {
                status = "Badan tidak terdeteksi";
                return;
            }

            var img = result.poseLandmarks[0].landmarks;
            var world = result.poseWorldLandmarks[0].landmarks;

            // hidung, bahu, dan pergelangan kaki harus ada di layar
            foreach (int i in new[] { 0, 11, 12, 27, 28 })
            {
                if ((img[i].visibility ?? 0f) < 0.5f || img[i].y < 0f || img[i].y > 1f)
                {
                    status = i >= 27 ? "Kaki belum terlihat, mundur" : "Kepala atau bahu belum terlihat";
                    return;
                }
            }

            // duduk: lutut hampir sejajar pinggul
            if (world[25].y - world[23].y < 0.2f || world[26].y - world[24].y < 0.2f)
            {
                status = "Silakan berdiri tegak";
                return;
            }

            float bahuLayar = new Vector2((img[11].x - img[12].x) * cameraAspect, img[11].y - img[12].y).magnitude;
            float bahuMeter = new Vector2(world[11].x - world[12].x, world[11].y - world[12].y).magnitude;
            if (bahuMeter < 0.1f) { status = "Hadap ke kamera"; return; }

            float y = img[0].y - (hidungKePuncak + jarakMeter) * bahuLayar / bahuMeter;
            lock (kunci) { sampel = new Vector2(img[0].x, y); adaSampel = true; }
        }

        public void Ulangi()
        {
            target.Clear();
            targetX.Clear();
            Selesai = false;
            mulaiBeda = -1f;
            kotakCek.gameObject.SetActive(false);
        }

        private void Update()
        {
            Vector2 s = Vector2.zero;
            bool baru;
            lock (kunci)
            {
                baru = adaSampel;
                if (baru) { s = sampel; adaSampel = false; }
            }

            if (!baru)
            {
                // pemain pergi: siap untuk pemain berikutnya
                if ((Selesai || target.Count > 0) && Time.time - terakhirTerlihat > 2f) Ulangi();
                return;
            }
            terakhirTerlihat = Time.time;

            if (Selesai)
            {
                // tinggi berubah cukup lama: kemungkinan pemain sudah ganti
                if (Mathf.Abs(s.y - hasil) < 0.07f) mulaiBeda = -1f;
                else if (mulaiBeda < 0f) mulaiBeda = Time.time;
                else if (Time.time - mulaiBeda > 2.5f) Ulangi();
                return;
            }

            // Pastikan posisi target bisa masuk ke area webcam sebelum
            // mengumpulkan sampel stabil. Jangan memaksa posisi kotak turun.
            float xSampel = balikX ? 1f - s.x : s.x;
            if (!CobaPosisikanKotak(xSampel, s.y))
            {
                target.Clear();
                targetX.Clear();
                return;
            }

            target.Add(s.y);
            targetX.Add(s.x);
            status = "Kalibrasi " + target.Count + "/" + jumlahSampel;
            if (target.Count < jumlahSampel) return;

            target.Sort();
            targetX.Sort();
            if (target[target.Count * 9 / 10] - target[target.Count / 10] > 0.06f)
            {
                target.Clear(); // masih bergerak
                targetX.Clear();
                return;
            }

            hasil = target[target.Count / 2];
            float x = targetX[targetX.Count / 2];
            if (balikX) x = 1f - x;

            // Gunakan median hasil kalibrasi pada area webcam yang sebenarnya.
            if (!CobaPosisikanKotak(x, hasil))
            {
                target.Clear();
                targetX.Clear();
                return;
            }

            kotakCek.gameObject.SetActive(true);
            // Periksa lagi setelah model benar-benar aktif, sehingga ukuran
            // visual renderer juga ikut diperhitungkan.
            if (!KotakMuatDiWebcam(true))
            {
                Ulangi();
                status = "Ruang untuk Kotak Cek belum cukup. Sesuaikan posisi.";
                return;
            }

            Selesai = true;
            status = "Selesai";
            BunyikanBerhasil();
        }

        // Dipanggil sekali setiap kalibrasi berhasil.
        private void BunyikanBerhasil()
        {
            if (suaraBerhasil == null) return;
            if (pemutar == null)
            {
                pemutar = gameObject.AddComponent<AudioSource>();
                pemutar.playOnAwake = false;
                pemutar.spatialBlend = 0f; // suara 2D
            }
            pemutar.Stop();
            pemutar.PlayOneShot(suaraBerhasil, volumeSuara);
        }

        // Konversi koordinat MediaPipe (y=0 di atas kamera) ke anchor parent
        // KotakCek. Gameplay dapat menggunakan fungsi yang sama.
        // Dipanggil hanya dari main thread, bukan callback MediaPipe.
        public bool CobaKoordinatWebcam(float x, float y, out Vector2 anchor)
        {
            anchor = Vector2.zero;
            if (areaWebcam == null || kotakCek == null) return false;

            var induk = kotakCek.parent as RectTransform;
            Rect frame = areaWebcam.rect;
            if (induk == null || frame.width <= 0f || frame.height <= 0f ||
                induk.rect.width <= 0f || induk.rect.height <= 0f)
                return false;

            Vector3 lokalWebcam = new Vector3(
                Mathf.LerpUnclamped(frame.xMin, frame.xMax, x),
                Mathf.LerpUnclamped(frame.yMax, frame.yMin, y),
                0f);
            Vector2 titikLayar = RectTransformUtility.WorldToScreenPoint(
                KameraCanvas(areaWebcam), areaWebcam.TransformPoint(lokalWebcam));

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                induk, titikLayar, KameraCanvas(induk), out Vector2 lokalInduk))
                return false;

            anchor = new Vector2(
                (lokalInduk.x - induk.rect.xMin) / induk.rect.width,
                (lokalInduk.y - induk.rect.yMin) / induk.rect.height);
            return true;
        }

        private bool CobaPosisikanKotak(float x, float y)
        {
            if (!CobaKoordinatWebcam(x, y, out Vector2 anchor))
            {
                status = "Menunggu area webcam";
                return false;
            }

            if (x < 0f || x > 1f)
            {
                status = "Berdirilah di dalam area kamera";
                return false;
            }
            if (y < 0f || y > 1f)
            {
                status = "Ruang di atas kepala belum cukup. Sesuaikan posisi.";
                return false;
            }

            kotakCek.anchorMin = kotakCek.anchorMax = anchor;
            kotakCek.pivot = new Vector2(0.5f, 0f);
            kotakCek.anchoredPosition = Vector2.zero;
            kotakCek.ForceUpdateRectTransforms();

            if (!KotakMuatDiWebcam(false))
            {
                status = "Ruang untuk Kotak Cek belum cukup. Sesuaikan posisi.";
                return false;
            }
            return true;
        }

        private static Camera KameraCanvas(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : (canvas.worldCamera != null ? canvas.worldCamera : Camera.main);
        }

        private Rect RectLayar(RectTransform rect)
        {
            rect.GetWorldCorners(sudutLayar);
            Camera kamera = KameraCanvas(rect);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 sudut in sudutLayar)
            {
                Vector2 titik = RectTransformUtility.WorldToScreenPoint(kamera, sudut);
                min = Vector2.Min(min, titik);
                max = Vector2.Max(max, titik);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private bool KotakMuatDiWebcam(bool periksaModel)
        {
            Rect frame = RectLayar(areaWebcam);
            Rect batas = RectLayar(kotakCek);
            if (frame.width <= 1f || frame.height <= 1f) return false;

            if (periksaModel)
            {
                Camera kamera = KameraCanvas(kotakCek);
                // Jika model memiliki renderer 3D, sertakan batas visualnya.
                foreach (var renderer in kotakCek.GetComponentsInChildren<Renderer>())
                {
                    Bounds b = renderer.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 sudut = new Vector3(
                            (i & 1) == 0 ? b.min.x : b.max.x,
                            (i & 2) == 0 ? b.min.y : b.max.y,
                            (i & 4) == 0 ? b.min.z : b.max.z);
                        Vector2 titik = RectTransformUtility.WorldToScreenPoint(kamera, sudut);
                        batas = Rect.MinMaxRect(
                            Mathf.Min(batas.xMin, titik.x), Mathf.Min(batas.yMin, titik.y),
                            Mathf.Max(batas.xMax, titik.x), Mathf.Max(batas.yMax, titik.y));
                    }
                }
            }

            // Sediakan jarak aman visual agar kotak berputar tidak bersinggungan
            // dengan sisi atas webcam (batas area informasi).
            float jarakAman = Mathf.Max(frame.height * .015f,
                Mathf.Max(batas.width, batas.height) * .12f);
            return batas.xMin >= frame.xMin + jarakAman &&
                   batas.xMax <= frame.xMax - jarakAman &&
                   batas.yMin >= frame.yMin + jarakAman &&
                   batas.yMax <= frame.yMax - jarakAman;
        }

        private void OnGUI()
        {
            // Panel status mengikuti posisi webcam bagian bawah.
            float lebarGambar = Mathf.Min(Screen.width, Screen.height * cameraAspect);
            Rect frame = Rect.MinMaxRect((Screen.width - lebarGambar) / 2f, 0f,
                (Screen.width + lebarGambar) / 2f, Screen.height);
            if (areaWebcam != null)
            {
                Rect aktual = RectLayar(areaWebcam);
                if (aktual.width > 1f && aktual.height > 1f) frame = aktual;
            }

            float lebar = frame.width * 0.25f;
            float tinggi = frame.height * 0.20f;
            var area = new Rect(frame.xMax - lebar - frame.width * 0.02f,
                Screen.height - frame.center.y - tinggi / 2f, lebar, tinggi);

            // latar biru
            GUI.color = new Color(0.10f, 0.53f, 0.88f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;

            var gaya = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.035f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            gaya.normal.textColor = Color.white;
            GUI.Label(area, status, gaya);
        }
    }
}