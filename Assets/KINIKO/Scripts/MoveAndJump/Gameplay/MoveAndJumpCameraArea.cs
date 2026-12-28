using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // Tempatkan pada Body (parent langsung Annotatable Screen).
    // Layout webcam dipakai sejak kalibrasi, bukan baru saat soal tampil.
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(RectTransform))]
    public class MoveAndJumpCameraArea : MonoBehaviour
    {
        [SerializeField] private RectTransform areaWebcam;

        // Harus sama dengan batas header pada MoveAndJumpUI.
        private const float BatasAtasAreaBermain = 0.78f;
        private RectTransform body;
        private readonly Vector3[] sudut = new Vector3[4];

        private void Awake()
        {
            body = GetComponent<RectTransform>();

            // Jangan biarkan layout parent mengembalikan Body ke layar penuh.
            var layout = GetComponent<LayoutElement>();
            if (layout == null) layout = gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            if (areaWebcam == null)
            {
                Debug.LogError("MoveAndJumpCameraArea: isi Area Webcam dengan Annotatable Screen.");
                enabled = false;
                return;
            }

            if (areaWebcam.parent != body)
            {
                Debug.LogError("MoveAndJumpCameraArea: Annotatable Screen harus menjadi anak langsung Body.");
                enabled = false;
                return;
            }

            AturArea();
        }

        private void OnEnable() { Canvas.willRenderCanvases += AturArea; }
        private void OnDisable() { Canvas.willRenderCanvases -= AturArea; }

        // Update lebih awal agar HeightCalibration membaca area yang benar.
        private void Update() { AturArea(); }

        // Periksa kembali setelah Auto Fit dan pembaruan gambar kamera.
        private void LateUpdate() { AturArea(); }

        private void AturArea()
        {
            var induk = body.parent as RectTransform;
            if (induk == null || Screen.width < 2 || Screen.height < 2) return;
            Rect r = induk.rect;
            if (r.width <= 0f || r.height <= 0f) return;

            // Tentukan area bermain dari koordinat layar nyata, bukan dari
            // asumsi bahwa parent Body pasti memenuhi seluruh layar.
            Camera kamera = KameraCanvas(induk);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    induk, Vector2.zero, kamera, out Vector2 bawahKiri) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    induk, new Vector2(Screen.width, Screen.height * BatasAtasAreaBermain),
                    kamera, out Vector2 atasKanan)) return;

            Vector2 min = new Vector2((bawahKiri.x - r.xMin) / r.width,
                (bawahKiri.y - r.yMin) / r.height);
            Vector2 max = new Vector2((atasKanan.x - r.xMin) / r.width,
                (atasKanan.y - r.yMin) / r.height);

            if ((body.anchorMin - min).sqrMagnitude > 0.00000001f ||
                (body.anchorMax - max).sqrMagnitude > 0.00000001f ||
                body.offsetMin.sqrMagnitude > 0.001f ||
                body.offsetMax.sqrMagnitude > 0.001f)
            {
                body.anchorMin = min;
                body.anchorMax = max;
                body.offsetMin = Vector2.zero;
                body.offsetMax = Vector2.zero;
                body.ForceUpdateRectTransforms();
            }

            // Auto Fit MediaPipe tetap digunakan. Jika ukuran aktualnya
            // masih memakai layar penuh, skala seluruh Annotatable Screen
            // beserta annotation layer secara seragam agar masuk ke Body.
            // Jangan crop webcam atau ganti rasio gambar.
            Rect frame = RectLayar(areaWebcam);
            Rect ruang = RectLayar(body);
            if (frame.width < 2f || frame.height < 2f ||
                ruang.width < 2f || ruang.height < 2f) return;

            float faktor = Mathf.Min(ruang.width / frame.width, ruang.height / frame.height);
            if (faktor > 0f && Mathf.Abs(faktor - 1f) > 0.001f)
            {
                Vector3 skala = areaWebcam.localScale;
                areaWebcam.localScale = new Vector3(skala.x * faktor, skala.y * faktor, skala.z);
                areaWebcam.ForceUpdateRectTransforms();
                frame = RectLayar(areaWebcam);
            }

            // Pusatkan frame di area bermain, termasuk jika ada letterbox.
            Camera kameraBody = KameraCanvas(body);
            if ((ruang.center - frame.center).sqrMagnitude > 0.04f &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    body, frame.center, kameraBody, out Vector2 pusatFrame) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    body, ruang.center, kameraBody, out Vector2 pusatRuang))
            {
                Vector2 geser = pusatRuang - pusatFrame;
                areaWebcam.anchoredPosition += geser;
                areaWebcam.ForceUpdateRectTransforms();
            }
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
            rect.GetWorldCorners(sudut);
            Camera kamera = KameraCanvas(rect);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 p in sudut)
            {
                Vector2 layar = RectTransformUtility.WorldToScreenPoint(kamera, p);
                min = Vector2.Min(min, layar);
                max = Vector2.Max(max, layar);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
