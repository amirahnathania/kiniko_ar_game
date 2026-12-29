using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // Animasi ala Mario: kotak terpantul, +1 / 0 keluar, berputar, lalu masuk lagi.
    public class AnimasiKotak : MonoBehaviour
    {
        [Header("Model")]
        [SerializeField] private GameObject modelPlus1;
        [SerializeField] private GameObject modelNol;
        [SerializeField] private float rotasiAwal = 180f; // ubah ke 0 kalau tulisan terbalik

        [Header("Suara")]
        [SerializeField] private AudioClip suaraBenar;
        [SerializeField] private AudioClip suaraSalah;
        [SerializeField, Range(0f, 1f)] private float volumeSalah = 0.5f;

        [Header("Waktu (total 1,5 detik)")]
        [SerializeField] private float waktuNaik = 0.35f;
        [SerializeField] private float waktuPutar = 0.8f;
        [SerializeField] private float waktuTurun = 0.35f;

        [Header("Ukuran")]
        [SerializeField] private float ukuranAngka = 1.6f;  // dibanding tinggi kotak
        [SerializeField] private float tinggiPantul = 0.35f; // dibanding tinggi kotak

        private const int Layer = 30;
        private RectTransform kotak;
        private Vector2 anchorAwal;
        private GameObject panggung, kanvas;
        private RenderTexture tekstur;
        private Coroutine jalan;
        private AudioSource pemutar;

        public void Mainkan(RectTransform kotakCek, bool benar, Func<float> doronganKepala,
            float jedaSuara = 0f)
        {
            Berhenti();
            GameObject model = benar ? modelPlus1 : modelNol;
            if (model == null)
            {
                Debug.LogError("AnimasiKotak: isi Model Plus 1 dan Model Nol di Inspector.");
                return;
            }
            kotak = kotakCek;
            anchorAwal = kotak.anchorMin;
            jalan = StartCoroutine(Animasi(model, doronganKepala,
                benar ? suaraBenar : suaraSalah, jedaSuara));
        }

        private void Bunyikan(AudioClip suara)
        {
            if (suara == null) return;
            if (pemutar == null)
            {
                pemutar = gameObject.AddComponent<AudioSource>();
                pemutar.playOnAwake = false;
                pemutar.spatialBlend = 0f; // suara 2D
            }
            pemutar.Stop();
            pemutar.PlayOneShot(suara, suara == suaraSalah ? volumeSalah : 1f);
        }

        public void Berhenti()
        {
            if (jalan != null) StopCoroutine(jalan);
            jalan = null;
            if (kotak != null) { kotak.anchorMin = kotak.anchorMax = anchorAwal; kotak = null; }
            if (panggung != null) Destroy(panggung);
            if (kanvas != null) Destroy(kanvas);
            if (tekstur != null) { tekstur.Release(); Destroy(tekstur); }
        }

        private void OnDestroy() => Berhenti();

        private IEnumerator Animasi(GameObject model, Func<float> doronganKepala,
            AudioClip suara, float jeda)
        {
            Transform putar = BuatPanggung(model);

            kanvas = new GameObject("CanvasAngka", typeof(Canvas));
            var canvas = kanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 102;

            // Masker mulai dari sisi atas kotak, jadi angka terlihat keluar-masuk kotak.
            var masker = new GameObject("Masker", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            masker.SetParent(kanvas.transform, false);
            masker.anchorMin = masker.anchorMax = Vector2.zero;
            masker.pivot = new Vector2(0.5f, 0f);

            var gambar = new GameObject("Angka", typeof(RectTransform), typeof(RawImage))
                .GetComponent<RawImage>();
            gambar.transform.SetParent(masker, false);
            gambar.texture = tekstur;
            gambar.raycastTarget = false;
            var rt = gambar.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);

            float total = waktuNaik + waktuPutar + waktuTurun;
            float tinggiAnchor = KotakDiLayar().height /
                Mathf.Max(1f, Screen.height);
            float dorong = 0f;
            bool sudahBunyi = false;

            for (float t = 0f; t < total + jeda; t += Time.deltaTime)
            {
                // 1. Kotak terpantul, mengikuti dorongan kepala
                float pantul = t < 0.3f
                    ? Mathf.Sin(t / 0.3f * Mathf.PI) * tinggiAnchor * tinggiPantul : 0f;
                float target = t < 0.45f && doronganKepala != null
                    ? Mathf.Clamp(doronganKepala(), 0f, tinggiAnchor) : 0f;
                dorong = Mathf.Lerp(dorong, target, Time.deltaTime * 18f);
                kotak.anchorMin = kotak.anchorMax =
                    anchorAwal + Vector2.up * Mathf.Max(pantul, dorong);
                kotak.ForceUpdateRectTransforms();

                // 2. Angka naik, berhenti sambil berputar, lalu turun
                // angka dan suaranya muncul bersamaan, setelah suara lompat
                float ta = t - jeda;
                if (ta >= 0f && !sudahBunyi) { Bunyikan(suara); sudahBunyi = true; }
                gambar.enabled = ta >= 0f;

                Rect k = KotakDiLayar();
                float s = k.height * ukuranAngka;
                masker.anchoredPosition = new Vector2(k.center.x, k.yMax);
                masker.sizeDelta = new Vector2(s, Mathf.Max(0f, Screen.height - k.yMax));
                rt.sizeDelta = new Vector2(s, s);

                float bawah = -s * 0.5f;
                float atas = Mathf.Min(s * 0.55f, Screen.height - k.yMax - s * 0.35f);
                float y = atas, sudut = 0f;
                if (ta < waktuNaik)
                {
                    float p = Mathf.Clamp01(ta / waktuNaik);
                    y = Mathf.Lerp(bawah, atas, 1f - (1f - p) * (1f - p)); // cepat lalu melambat
                }
                else if (ta < waktuNaik + waktuPutar)
                {
                    // minus = berputar ke kanan
                    sudut = -360f * Mathf.SmoothStep(0f, 1f, (ta - waktuNaik) / waktuPutar);
                }
                else
                {
                    float p = (ta - waktuNaik - waktuPutar) / waktuTurun;
                    y = Mathf.Lerp(atas, bawah, p * p); // makin cepat masuk kotak
                }
                rt.anchoredPosition = new Vector2(0f, y);
                putar.localRotation = Quaternion.Euler(0f, sudut, 0f);
                yield return null;
            }

            jalan = null;
            Berhenti();
        }

        // Model dirender terpisah supaya selalu terlihat di atas UI permainan.
        private Transform BuatPanggung(GameObject model)
        {
            panggung = new GameObject("PanggungAngka");
            panggung.transform.position = Vector3.one * 20000f;

            tekstur = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);

            var kamera = new GameObject("Kamera", typeof(Camera)).GetComponent<Camera>();
            kamera.transform.SetParent(panggung.transform, false);
            kamera.transform.localPosition = new Vector3(0f, 0f, -6f);
            kamera.orthographic = true;
            kamera.orthographicSize = 1.45f;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = Color.clear;
            kamera.cullingMask = 1 << Layer;
            kamera.targetTexture = tekstur;

            var putar = new GameObject("Putar").transform;
            putar.SetParent(panggung.transform, false);

            var hadap = new GameObject("Hadap").transform;
            hadap.SetParent(putar, false);
            hadap.localRotation = Quaternion.Euler(0f, rotasiAwal, 0f);

            var isi = Instantiate(model, hadap, false);
            // FBX dari Blender membawa kamera dan lampu sendiri: matikan.
            foreach (var c in isi.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in isi.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var x in isi.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = Layer;

            var renderers = isi.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                float skala = 2f / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.y));
                Vector3 pusat = hadap.InverseTransformPoint(b.center);
                hadap.localScale = Vector3.one * skala;
                hadap.localPosition = -(hadap.localRotation * pusat) * skala;
            }

            Lampu(new Vector3(-2.5f, 2f, -3.5f), 12f);
            Lampu(new Vector3(2.5f, -1f, -3f), 6f);
            return putar;
        }

        private void Lampu(Vector3 posisi, float kuat)
        {
            var l = new GameObject("Lampu", typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(panggung.transform, false);
            l.transform.localPosition = posisi;
            l.type = LightType.Point;
            l.range = 12f;
            l.intensity = kuat;
            l.cullingMask = 1 << Layer;
        }

        // Posisi kotak 3D di layar (pixel).
        private Rect KotakDiLayar()
        {
            var canvas = kotak.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : (canvas.worldCamera != null ? canvas.worldCamera : Camera.main);

            Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
            var renderers = kotak.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = new Vector3(
                        (i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    Vector2 layar = RectTransformUtility.WorldToScreenPoint(cam, p);
                    min = Vector2.Min(min, layar);
                    max = Vector2.Max(max, layar);
                }
            }
            if (renderers.Length == 0)
            {
                var sudut = new Vector3[4];
                kotak.GetWorldCorners(sudut);
                min = RectTransformUtility.WorldToScreenPoint(cam, sudut[0]);
                max = RectTransformUtility.WorldToScreenPoint(cam, sudut[2]);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}