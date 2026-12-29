using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.UI
{
    public class CalibrationHeaderUI : MonoBehaviour
    {
        public enum ModeKalibrasi
        {
            MoveAndJump,
            BubbleGrab
        }

        [Header("Mode")]
        [SerializeField] private ModeKalibrasi mode = ModeKalibrasi.MoveAndJump;
        [SerializeField] private TMP_FontAsset font;

        [Header("Area Webcam")]
        [SerializeField] private RectTransform areaWebcam;

        private const float BatasBawahHeader = .78f;
        private static readonly Color warnaLatar = new Color32(194, 222, 240, 255);
        private static readonly Color warnaTeks = new Color32(35, 38, 56, 255);

        private GameObject canvasObject;
        private RectTransform areaHeader;
        private readonly Vector3[] sudutWebcam = new Vector3[4];
        private TextMeshProUGUI judul;
        private Sprite roundedSprite;
        private Texture2D roundedTexture;
        private bool tampil = true;

        private void Awake()
        {
            BuatHeader();
        }

        private void OnEnable()
        {
            if (canvasObject != null) canvasObject.SetActive(tampil);
        }

        private void LateUpdate()
        {
            if (tampil) SesuaikanLebarHeader();
        }

        private void OnDisable()
        {
            if (canvasObject != null) canvasObject.SetActive(false);
        }

        private void BuatHeader()
        {
            canvasObject = new GameObject("CanvasHeaderKalibrasi",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            roundedTexture = BuatTeksturBulat();
            roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(20, 20, 20, 20));

            var latar = Kotak("AreaInformasiKalibrasi", canvasObject.transform,
                new Vector2(0f, BatasBawahHeader), Vector2.one, warnaLatar, false);

            areaHeader = latar.rectTransform;

            var kartu = Kotak("KartuKalibrasi", latar.rectTransform,
                new Vector2(.185f, .13f), new Vector2(.815f, .87f),
                Color.white, true);
            kartu.pixelsPerUnitMultiplier = .70f;

            var label = Panel("JudulKalibrasi", kartu.rectTransform,
                new Vector2(.035f, .08f), new Vector2(.965f, .92f));
            judul = label.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) judul.font = font;
            judul.color = warnaTeks;
            judul.alignment = TextAlignmentOptions.Center;
            judul.fontSize = 50;
            judul.enableAutoSizing = true;
            judul.fontSizeMin = 14;
            judul.fontSizeMax = 50;
            judul.overflowMode = TextOverflowModes.Ellipsis;
            judul.raycastTarget = false;

            PerbaruiJudul();
            SesuaikanLebarHeader();
            canvasObject.SetActive(tampil && isActiveAndEnabled);
        }

        private void SesuaikanLebarHeader()
        {
            if (areaHeader == null || areaWebcam == null || Screen.width < 2)
                return;

            var canvasWebcam = areaWebcam.GetComponentInParent<Canvas>();
            if (canvasWebcam != null)
                canvasWebcam = canvasWebcam.rootCanvas;

            Camera kamera = canvasWebcam != null &&
                canvasWebcam.renderMode != RenderMode.ScreenSpaceOverlay
                ? (canvasWebcam.worldCamera != null
                    ? canvasWebcam.worldCamera
                    : Camera.main)
                : null;

            areaWebcam.GetWorldCorners(sudutWebcam);

            float kiri = float.MaxValue;
            float kanan = float.MinValue;
            float bawah = float.MaxValue;
            float atas = float.MinValue;

            foreach (Vector3 sudut in sudutWebcam)
            {
                Vector2 titik = RectTransformUtility.WorldToScreenPoint(kamera, sudut);

                kiri = Mathf.Min(kiri, titik.x);
                kanan = Mathf.Max(kanan, titik.x);
                bawah = Mathf.Min(bawah, titik.y);
                atas = Mathf.Max(atas, titik.y);
            }

            kiri = Mathf.Clamp(kiri, 0f, Screen.width);
            kanan = Mathf.Clamp(kanan, 0f, Screen.width);

            bool siap = areaWebcam.gameObject.activeInHierarchy &&
                kanan - kiri > 2f && atas - bawah > 2f;

            if (areaHeader.gameObject.activeSelf != siap)
                areaHeader.gameObject.SetActive(siap);

            if (!siap) return;

            Vector2 min = new Vector2(kiri / Screen.width, BatasBawahHeader);
            Vector2 max = new Vector2(kanan / Screen.width, 1f);

            if (areaHeader.anchorMin != min || areaHeader.anchorMax != max)
            {
                areaHeader.anchorMin = min;
                areaHeader.anchorMax = max;
                areaHeader.offsetMin = Vector2.zero;
                areaHeader.offsetMax = Vector2.zero;
            }
        }

        private void PerbaruiJudul()
        {
            if (judul == null) return;
            judul.text = mode == ModeKalibrasi.BubbleGrab
                ? "Kalibrasi Tangan"
                : "Kalibrasi Tinggi Badan";
        }
        public void AturMode(ModeKalibrasi modeBaru)
        {
            mode = modeBaru;
            PerbaruiJudul();
        }

        public void Tampilkan()
        {
            tampil = true;
            if (canvasObject != null) canvasObject.SetActive(isActiveAndEnabled);
        }

        public ModeKalibrasi Mode => mode;

        public void TampilkanJudul(string teks)
        {
            if (judul == null) return;

            judul.text = teks;
            Tampilkan();
        }

        public void Sembunyikan()
        {
            tampil = false;
            if (canvasObject != null) canvasObject.SetActive(false);
        }

        private static RectTransform Panel(string nama, Transform parent,
            Vector2 min, Vector2 max)
        {
            var obj = new GameObject(nama, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Image Kotak(string nama, Transform parent, Vector2 min,
            Vector2 max, Color warna, bool bulat)
        {
            var rect = Panel(nama, parent, min, max);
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
            if (canvasObject != null) Destroy(canvasObject);
            if (roundedSprite != null) Destroy(roundedSprite);
            if (roundedTexture != null) Destroy(roundedTexture);
        }
    }
}