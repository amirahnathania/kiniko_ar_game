using System.Collections.Generic;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using UnityEngine;

namespace Kiniko.Gameplay
{
    public class HeightCalibration : MonoBehaviour
    {
        [SerializeField] private RectTransform kotakCek;
        [SerializeField] private float cameraAspect = 16f / 9f;
        [SerializeField] private float jarakMeter = 0.25f;       // 25 cm di atas kepala
        [SerializeField] private float hidungKePuncak = 0.13f;   // hidung ke ubun-ubun
        [SerializeField] private int jumlahSampel = 30;
        [SerializeField] private bool balikX = false;            // centang kalau kiri-kanan terbalik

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

            // gambar kamera lebih sempit dari layar, jadi x disesuaikan
            var induk = (RectTransform)kotakCek.parent;
            float layarX = 0.5f + (x - 0.5f) * induk.rect.height * cameraAspect / induk.rect.width;
            float layarY = Mathf.Clamp(1f - hasil, 0f, 0.85f);

            kotakCek.anchorMin = kotakCek.anchorMax = new Vector2(layarX, layarY);
            kotakCek.pivot = new Vector2(0.5f, 0f);
            kotakCek.anchoredPosition = Vector2.zero;
            kotakCek.gameObject.SetActive(true);
            Selesai = true;
            status = "Selesai";
        }

        private void OnGUI()
        {
            // ukuran gambar kamera di layar (di tengah)
            float lebarGambar = Mathf.Min(Screen.width, Screen.height * cameraAspect);
            float kananGambar = (Screen.width + lebarGambar) / 2f;

            float lebar = lebarGambar * 0.25f;
            float tinggi = Screen.height * 0.16f;
            var area = new Rect(kananGambar - lebar - lebarGambar * 0.02f,
                                (Screen.height - tinggi) / 2f, lebar, tinggi);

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