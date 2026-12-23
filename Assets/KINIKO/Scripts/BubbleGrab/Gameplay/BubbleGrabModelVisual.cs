using UnityEngine;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // One 3D model + one camera shared by all four answer bubbles.
    // Does not change the answer model, hit test, timer or CanvasGroup pop effect.
    public class BubbleGrabModelVisual : MonoBehaviour
    {
        private GameObject stage;
        private Camera previewCamera;
        private RenderTexture target;

        public bool SiapkanModel(GameObject aset)
        {
            if (target != null) return true;

            if (aset == null)
            {
                Debug.LogWarning("[KINIKO] Model Bubble belum diisi pada Inspector BubbleGrabCalibration. " +
                    "Bubble sprite bawaan tetap digunakan.");
                return false;
            }

            // Instantiate in an inactive hierarchy: an FBX may contain its own
            // camera/light. Those must never become active in the actual game.
            stage = new GameObject("BubbleGrab_ModelPreview");
            stage.SetActive(false);
            GameObject model = Instantiate(aset, stage.transform, false);
            model.name = "ModelBubble";

            // Only use the visual meshes of the asset. In particular, an imported
            // Blender camera with no Target Texture would draw across the game view.
            foreach (Camera kameraAsli in model.GetComponentsInChildren<Camera>(true))
            {
                kameraAsli.enabled = false;
                if (kameraAsli.CompareTag("MainCamera"))
                    kameraAsli.tag = "Untagged";
            }
            foreach (Light lampuAsli in model.GetComponentsInChildren<Light>(true))
                lampuAsli.enabled = false;
            foreach (AudioListener listener in model.GetComponentsInChildren<AudioListener>(true))
                listener.enabled = false;
            // Use a separate render layer, and position the preview far from gameplay.
            // Layer 2 is Unity's built-in Ignore Raycast layer.
            const int layer = 2;
            int mask = 1 << layer;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            foreach (Collider2D c in model.GetComponentsInChildren<Collider2D>(true))
                c.enabled = false;

            // The imported cameras are disabled before any object is activated.
            // Keep the stage away from the real scene even during bounds setup.
            stage.transform.position = new Vector3(0f, -10000f, 0f);
            model.SetActive(true);
            stage.SetActive(true);

            if (!AmbilBounds(model, out Bounds bounds))
            {
                Debug.LogWarning("[KINIKO] Bubble.fbx tidak memiliki renderer yang aktif.");
                Bersihkan();
                return false;
            }

            // Normalize import size and center it, independent of the FBX pivot.
            float ukuran = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (ukuran <= 0.0001f)
            {
                Debug.LogWarning("[KINIKO] Ukuran Bubble.fbx terlalu kecil atau tidak valid.");
                Bersihkan();
                return false;
            }
            model.transform.localScale *= 1.8f / ukuran;
            if (!AmbilBounds(model, out bounds))
            {
                Bersihkan();
                return false;
            }
            // Center the model relative to the preview stage, not world origin.
            model.transform.position += stage.transform.position - bounds.center;
            float halfSize = Mathf.Max(bounds.extents.x, bounds.extents.y);

            target = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32)
            {
                name = "BubbleGrabModelRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false
            };
            if (!target.Create())
            {
                Debug.LogWarning("[KINIKO] RenderTexture model bubble gagal dibuat.");
                Bersihkan();
                return false;
            }

            // Configure the camera while inactive; it must never render to Display 1.
            GameObject cameraObject = new GameObject("KameraModelBubble");
            cameraObject.SetActive(false);
            cameraObject.transform.SetParent(stage.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -4f);
            cameraObject.transform.localRotation = Quaternion.identity;
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false;
            cameraObject.tag = "Untagged";
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCamera.targetTexture = target;
            previewCamera.cullingMask = mask;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = Mathf.Max(0.1f, halfSize * 1.07f);
            previewCamera.aspect = 1f;
            previewCamera.nearClipPlane = 0.01f;
            previewCamera.farClipPlane = 12f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.depth = -100f;
            previewCamera.enabled = true;
            cameraObject.SetActive(true);

            // Local preview lights won't illuminate the real gameplay camera.
            BuatLampu("Key", new Vector3(-2f, 3f, -3f), 4f, mask);
            BuatLampu("Fill", new Vector3(2f, 1f, -2f), 2f, mask);

            Debug.Log("[KINIKO] Model Bubble.fbx berhasil disiapkan.");
            return true;
        }

        // Call after adding Button, before creating the answer label. Keep
        // the original Image and RectTransform as the game's bubble reference.
        public void Pasang(Image image, Button button)
        {
            if (target == null || image == null || button == null) return;

            var go = new GameObject("VisualBubbleFBX", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(image.transform, false);
            go.transform.SetAsFirstSibling();
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            RawImage raw = go.GetComponent<RawImage>();
            raw.texture = target;
            raw.color = image.color;
            raw.raycastTarget = image.raycastTarget;
            // Mouse clicks on the RawImage bubble propagate to the existing Button.
            button.targetGraphic = raw;
            image.enabled = false;
            // CanvasGroup + RectTransform on the parent still control the pop animation.
        }

        private static bool AmbilBounds(GameObject model, out Bounds hasil)
        {
            hasil = new Bounds();
            bool ada = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || r.bounds.size.sqrMagnitude <= 0f) continue;
                if (!ada)
                {
                    hasil = r.bounds;
                    ada = true;
                }
                else hasil.Encapsulate(r.bounds);
            }
            return ada;
        }

        private void BuatLampu(string nama, Vector3 posisi, float intensitas, int mask)
        {
            var go = new GameObject(nama, typeof(Light));
            go.transform.SetParent(stage.transform, false);
            go.transform.localPosition = posisi;
            Light lampu = go.GetComponent<Light>();
            lampu.type = LightType.Point;
            lampu.range = 8f;
            lampu.intensity = intensitas;
            lampu.cullingMask = mask;
            lampu.shadows = LightShadows.None;
        }

        private void OnEnable()
        {
            if (stage != null) stage.SetActive(true);
        }

        private void OnDisable()
        {
            if (stage != null) stage.SetActive(false);
        }

        private void OnDestroy()
        {
            Bersihkan();
        }

        private void Bersihkan()
        {
            if (stage != null) stage.SetActive(false);
            if (previewCamera != null)
            {
                previewCamera.enabled = false;
                previewCamera.targetTexture = null;
            }

            if (target != null)
            {
                target.Release();
                Destroy(target);
                target = null;
            }
            if (stage != null)
            {
                Destroy(stage);
                stage = null;
            }
            previewCamera = null;
        }
    }
}
