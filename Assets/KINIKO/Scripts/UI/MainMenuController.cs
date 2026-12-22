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
        private Sprite bulat;

        public void Setup(GameObject start, GameObject mode)
        {
            startPanel = start;
            modePanel = mode;
        }

        private void Awake() => ShowStart();

        public void ShowStart() => SetPanel(true);
        public void ShowModeSelect() => SetPanel(false);
        public void PlayBubbleGrab() => Load(bubbleGrabScene);

        public void PlayMoveAndJump()
        {
            if (popup == null) BuatPopup();
            popup.SetActive(true);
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

        private void BuatPopup()
        {
            bulat = BuatSpriteBulat();

            var gelap = Kotak("PopupCaraBermain", transform, Vector2.zero, Vector2.zero,
                new Color(0.1f, 0.07f, 0.25f, 0.7f), false);
            gelap.rectTransform.anchorMin = Vector2.zero;
            gelap.rectTransform.anchorMax = Vector2.one;
            popup = gelap.gameObject;

            var kartu = Kotak("Kartu", popup.transform, Vector2.zero, new Vector2(1300, 920), Color.white).transform;
            var layar = ((RectTransform)transform).rect;
            kartu.localScale = Vector3.one * Mathf.Min(1f, layar.height * 0.95f / 920f, layar.width * 0.95f / 1300f);

            Teks(kartu, "Cara Bermain Move and Jump", 70, Warna("#3B2A78"),
                new Vector2(0, 375), new Vector2(1200, 100));

            // lampu untuk karakter 3D
            var lampu = new GameObject("LampuKarakter", typeof(Light));
            lampu.GetComponent<Light>().type = LightType.Directional;
            lampu.transform.rotation = Quaternion.Euler(30, -20, 0);

            Langkah(kartu, -380, "#1887E0", "1. Geser ke\njawaban", 0);
            Langkah(kartu, 0, "#22B573", "2. Kembali\nke tengah", 1);
            Langkah(kartu, 380, "#8B45D6", "3. Lompat\nke kotak!", 2);

            Teks(kartu, "Geser ke kiri atau kanan untuk pilih jawaban,\n" +
                "kembali ke tengah, lalu lompat kena kotak!",
                46, Warna("#333333"), new Vector2(0, -178), new Vector2(1220, 150));

            var tombol = Kotak("Mengerti", kartu, new Vector2(0, -345), new Vector2(460, 130), Warna("#FF8A1F"));
            Teks(tombol.transform, "Mengerti", 58, Color.white, Vector2.zero, new Vector2(460, 130));
            tombol.gameObject.AddComponent<Button>().onClick.AddListener(() => Load(moveAndJumpScene));
            tombol.gameObject.AddComponent<ButtonPop>();
        }

        private void Langkah(Transform induk, float x, string warna, string judul, int jenis)
        {
            var k = Kotak("Langkah", induk, new Vector2(x, 90), new Vector2(350, 360), Warna(warna)).transform;

            var layar3D = new GameObject("Layar3D", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            layar3D.transform.SetParent(k, false);
            layar3D.rectTransform.sizeDelta = new Vector2(283, 230);
            layar3D.rectTransform.anchoredPosition = new Vector2(0, -62);
            layar3D.texture = BuatPanggung(jenis, Warna(warna));

            Teks(k, judul, 46, Color.white, new Vector2(0, 113), new Vector2(345, 125));
            if (jenis == 0)
            {
                Teks(k, "<", 70, Color.white, new Vector2(-145, -65), new Vector2(60, 90));
                Teks(k, ">", 70, Color.white, new Vector2(145, -65), new Vector2(60, 90));
            }
        }

        private RenderTexture BuatPanggung(int jenis, Color latar)
        {
            var panggung = new GameObject("Panggung3D").transform;
            panggung.position = new Vector3(1000 + jenis * 20, 0, 0);

            var hasil = new RenderTexture(640, 520, 24) { antiAliasing = 4 };
            var kamera = new GameObject("Kamera", typeof(Camera)).GetComponent<Camera>();
            kamera.transform.SetParent(panggung, false);
            kamera.transform.localPosition = new Vector3(0, 1.35f, -10);
            kamera.orthographic = true;
            kamera.orthographicSize = 1.8f;
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = latar;
            kamera.targetTexture = hasil;

            var orang = new GameObject("Orang").transform;
            orang.SetParent(panggung, false);

            Color kulit = Warna("#F2C09A"), rambut = Warna("#3A2418"), baju = Warna("#FF8A1F"),
                  celana = Warna("#24366B"), gelap = Warna("#1E1412");

            Bentuk(PrimitiveType.Capsule, orang, new Vector3(0, 0.75f, 0), new Vector3(0.6f, 0.45f, 0.4f), baju);
            Bentuk(PrimitiveType.Sphere, orang, new Vector3(0, 1.45f, 0), Vector3.one * 0.75f, kulit);
            Bentuk(PrimitiveType.Sphere, orang, new Vector3(0, 1.56f, 0.1f), Vector3.one * 0.78f, rambut);

            // wajah
            foreach (float sisi in new[] { -1f, 1f })
            {
                Bentuk(PrimitiveType.Sphere, orang, new Vector3(sisi * 0.13f, 1.48f, -0.35f), Vector3.one * 0.1f, gelap);
                Bentuk(PrimitiveType.Sphere, orang, new Vector3(sisi * 0.11f, 1.5f, -0.4f), Vector3.one * 0.03f, Color.white);
                Bentuk(PrimitiveType.Sphere, orang, new Vector3(sisi * 0.23f, 1.37f, -0.28f),
                    new Vector3(0.1f, 0.07f, 0.05f), Warna("#F08C8C"));
            }
            Bentuk(PrimitiveType.Sphere, orang, new Vector3(0, 1.3f, -0.35f),
                new Vector3(0.18f, 0.07f, 0.05f), Warna("#B5363C"));

            var gerak = orang.gameObject.AddComponent<AnimasiGerak>();
            gerak.jenis = jenis;
            gerak.tanganKiri = Anggota(orang, new Vector3(-0.3f, 1f, 0), new Vector3(-0.3f, -0.45f, 0), 0.17f, baju, kulit);
            gerak.tanganKanan = Anggota(orang, new Vector3(0.3f, 1f, 0), new Vector3(0.3f, -0.45f, 0), 0.17f, baju, kulit);
            Anggota(orang, new Vector3(-0.16f, 0.4f, 0), new Vector3(-0.05f, -0.68f, 0), 0.21f, celana, gelap);
            Anggota(orang, new Vector3(0.16f, 0.4f, 0), new Vector3(0.05f, -0.68f, 0), 0.21f, celana, gelap);

            if (jenis == 2)
            {
                var kotak = Bentuk(PrimitiveType.Cube, panggung, new Vector3(0, 2.7f, 0),
                    Vector3.one * 0.48f, Warna("#FFC928"));
                kotak.rotation = Quaternion.Euler(-22, 0, 0) * Quaternion.Euler(0, 40, 0);
            }
            return hasil;
        }

        private static Transform Anggota(Transform induk, Vector3 pangkal, Vector3 arah,
            float tebal, Color warna, Color warnaUjung)
        {
            var sendi = new GameObject("Sendi").transform;
            sendi.SetParent(induk, false);
            sendi.localPosition = pangkal;

            var batang = Bentuk(PrimitiveType.Capsule, sendi, arah / 2f,
                new Vector3(tebal, arah.magnitude / 2f, tebal), warna);
            batang.localRotation = Quaternion.FromToRotation(Vector3.up, arah);
            Bentuk(PrimitiveType.Sphere, sendi, arah, Vector3.one * (tebal + 0.05f), warnaUjung);
            return sendi;
        }

        private static Transform Bentuk(PrimitiveType jenis, Transform induk, Vector3 pos,
            Vector3 ukuran, Color warna)
        {
            var go = GameObject.CreatePrimitive(jenis);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(induk, false);
            go.transform.localPosition = pos;
            go.transform.localScale = ukuran;
            go.GetComponent<Renderer>().material.color = warna;
            return go.transform;
        }

        private Image Kotak(string nama, Transform induk, Vector2 pos, Vector2 ukuran,
            Color warna, bool sudutBulat = true)
        {
            var go = new GameObject(nama, typeof(RectTransform), typeof(Image));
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

        private static void Teks(Transform induk, string isi, float besar, Color warna,
            Vector2 pos, Vector2 ukuran)
        {
            var go = new GameObject("Teks", typeof(RectTransform));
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
            const int r = 40, s = r * 2 + 2;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < s; x++)
                for (int y = 0; y < s; y++)
                {
                    float dx = Mathf.Max(r - x, x - (s - 1 - r), 0);
                    float dy = Mathf.Max(r - y, y - (s - 1 - r), 0);
                    float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, s, s), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Color Warna(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }

    public class AnimasiGerak : MonoBehaviour
    {
        public int jenis; // 0 geser, 1 ke tengah, 2 lompat
        public Transform tanganKiri, tanganKanan;

        private void Update()
        {
            float t = Time.unscaledTime;
            float x = 0f, y = 0f, angkat = Mathf.Sin(t * 5f) * 15f;

            if (jenis == 0) x = Mathf.Sin(t * 2f) * 1.1f;
            else if (jenis == 1) x = Mathf.Lerp(-1.3f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Repeat(t * 0.6f, 1.4f)));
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
}