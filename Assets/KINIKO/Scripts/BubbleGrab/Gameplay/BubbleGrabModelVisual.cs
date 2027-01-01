using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Kiniko.Gameplay
{
    // Seperti MoveAndJumpUI.BubbleStage: mesh asli, material runtime,
    // lampu 3D dan kamera khusus. Empat bubble memakai atlas 2x2.
    public class BubbleGrabModelVisual : MonoBehaviour
    {
        private const int Layer = 31;
        private const float SetengahSel = 1.15f;
        private const int ResolusiSel = 512;
        private GameObject stage;
        private Camera previewCamera;
        private RenderTexture target;
        private Material[] material;
        private RawImage[] visual;
        private Color[] warnaMesh;
        private bool[] warnaSudahDiatur;

        public bool SiapkanModel(GameObject aset, Material sumber, int jumlah)
        {
            if (target != null) return true;
            if (jumlah < 1 || jumlah > 4) return false;

            Mesh mesh = CariMeshBubble(aset);
            if (mesh == null)
            {
                Debug.LogWarning("[KINIKO] Mesh Bubble.fbx tidak ditemukan. Isi Model Bubble di CalibrationPanel.", this);
                return false;
            }

            Bounds bounds = mesh.bounds;
            Vector3 ukuran = bounds.size;
            float terbesar = Mathf.Max(ukuran.x, Mathf.Max(ukuran.y, ukuran.z));
            if (terbesar < .0001f)
            {
                Debug.LogWarning("[KINIKO] Ukuran mesh bubble tidak valid.", this);
                return false;
            }

            Shader shader = null;
            if (sumber == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                {
                    Debug.LogWarning("[KINIKO] Shader Lit tidak ditemukan. Isi Material Bubble dari MoveAndJumpUI.", this);
                    return false;
                }
            }
            else if (sumber.shader == null || !sumber.shader.isSupported)
            {
                Debug.LogWarning("[KINIKO] Shader Material Bubble tidak didukung.", this);
                return false;
            }

            stage = new GameObject("BubbleGrab3DStage");
            stage.SetActive(false);
            stage.transform.position = new Vector3(10000f, 10000f, 10000f);

            target = new RenderTexture(ResolusiSel * 2, ResolusiSel * 2,
                24, RenderTextureFormat.ARGB32)
            {
                name = "BubbleGrab3DAtlas",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                antiAliasing = 1
            };
            if (!target.Create())
            {
                Debug.LogWarning("[KINIKO] RenderTexture bubble 3D gagal dibuat.", this);
                Bersihkan();
                return false;
            }

            var objKamera = new GameObject("KameraBubble3D", typeof(Camera));
            objKamera.transform.SetParent(stage.transform, false);
            objKamera.transform.localPosition = new Vector3(0f, 0f, -6f);
            previewCamera = objKamera.GetComponent<Camera>();
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = SetengahSel * 2f;
            previewCamera.aspect = 1f;
            previewCamera.nearClipPlane = .1f;
            previewCamera.farClipPlane = 18f;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.cullingMask = 1 << Layer;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.depth = -100f;
            previewCamera.targetTexture = target;

            material = new Material[jumlah];
            visual = new RawImage[jumlah];
            warnaMesh = new Color[jumlah];
            warnaSudahDiatur = new bool[jumlah];

            // Arahkan mesh yang pipih ke kamera, tetapi pertahankan bentuk
            // bulat asli Bubble.fbx. Normalisasi dari bounds seperti MoveAndJump.
            Quaternion rot = Quaternion.identity;
            float terkecil = Mathf.Min(ukuran.x, Mathf.Min(ukuran.y, ukuran.z));
            if (terkecil < terbesar * .65f)
            {
                if (ukuran.y <= ukuran.x && ukuran.y <= ukuran.z)
                    rot = Quaternion.Euler(90f, 0f, 0f);
                else if (ukuran.x <= ukuran.y && ukuran.x <= ukuran.z)
                    rot = Quaternion.Euler(0f, 90f, 0f);
            }
            float skala = 2.10f / terbesar;

            for (int i = 0; i < jumlah; i++)
            {
                // Seluruh material sumber disalin. Asset milik Move and Jump
                // tidak pernah diubah, sekalipun warna bubble berganti.
                var m = sumber != null ? new Material(sumber) : new Material(shader);
                m.name = "BubbleGrab_Material_" + i;
                if (sumber == null)
                {
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .55f);
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .55f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                }
                material[i] = m;

                var obj = new GameObject("Bubble3D_" + i,
                    typeof(MeshFilter), typeof(MeshRenderer));
                obj.layer = Layer;
                obj.transform.SetParent(stage.transform, false);
                obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.GetComponent<MeshRenderer>();
                // Satu material yang sama untuk setiap submesh model ini.
                var bahan = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int j = 0; j < bahan.Length; j++) bahan[j] = m;
                renderer.sharedMaterials = bahan;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                Vector3 pusat = new Vector3(
                    i % 2 == 0 ? -SetengahSel : SetengahSel,
                    i / 2 == 0 ? -SetengahSel : SetengahSel, 0f);
                obj.transform.localRotation = rot;
                obj.transform.localScale = Vector3.one * skala;
                obj.transform.localPosition = pusat - rot * (bounds.center * skala);
            }

            // Nilai pencahayaan mengikuti BubbleStage di MoveAndJumpUI.
            Cahaya("Key", new Vector3(-2.5f, 3f, -3.5f), 4.5f);
            Cahaya("Fill", new Vector3(2.5f, -1f, -3f), 2.5f);

            // Render hanya ketika warna berubah, bukan terus menerus.
            RenderPipelineManager.endCameraRendering += RenderSelesai;
            Camera.onPostRender += RenderSelesaiBuiltIn;
            stage.SetActive(true);
            previewCamera.enabled = true;

            Debug.Log("[KINIKO] Bubble Grab: mesh 3D dan material siap (" +
                material[0].shader.name + ").", this);
            return true;
        }

        // Memilih mesh bubble asli, bukan kamera, lampu atau objek Blender lain.
        private static Mesh CariMeshBubble(GameObject aset)
        {
            if (aset == null) return null;
            Mesh dipilih = null;
            float nilaiTerbaik = -1f;
            bool bernamaBubble = false;
            foreach (var filter in aset.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || mesh.vertexCount < 3) continue;
                Vector3 s = mesh.bounds.size;
                float nilai = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
                bool namaCocok = filter.name.IndexOf("bubble", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    mesh.name.IndexOf("bubble", StringComparison.OrdinalIgnoreCase) >= 0;
                if (dipilih == null || (namaCocok && !bernamaBubble) ||
                    (namaCocok == bernamaBubble && nilai > nilaiTerbaik))
                {
                    dipilih = mesh;
                    bernamaBubble = namaCocok;
                    nilaiTerbaik = nilai;
                }
            }
            return dipilih;
        }

        public void Pasang(Image image, Button button, int indeks)
        {
            if (target == null || image == null || button == null ||
                indeks < 0 || indeks >= visual.Length) return;

            var go = new GameObject("VisualBubble3D", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(image.transform, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var raw = go.GetComponent<RawImage>();
            raw.texture = target;
            raw.uvRect = new Rect((indeks % 2) * .5f, (indeks / 2) * .5f, .5f, .5f);
            raw.raycastTarget = false;
            visual[indeks] = raw;
            button.targetGraphic = raw;
            image.enabled = false;

            AturWarna(indeks, image.color);
        }

        // Warna diberikan ke shader 3D, bukan menimpa seluruh tekstur 3D.
        // Alpha UI tetap mengikuti aturan transparansi Bubble Grab sebelumnya.
        public bool AturWarna(int indeks, Color warna)
        {
            if (target == null || material == null || indeks < 0 ||
                indeks >= material.Length || visual[indeks] == null)
                return false;

            visual[indeks].color = new Color(1f, 1f, 1f, warna.a);
            Color warnaLit = new Color(warna.r, warna.g, warna.b, 1f);
            if (warnaSudahDiatur[indeks] && warnaMesh[indeks] == warnaLit)
                return true;

            warnaMesh[indeks] = warnaLit;
            warnaSudahDiatur[indeks] = true;
            var m = material[indeks];
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warnaLit);
            if (m.HasProperty("_Color")) m.SetColor("_Color", warnaLit);
            if (previewCamera != null) previewCamera.enabled = true;
            return true;
        }

        private void Cahaya(string nama, Vector3 posisi, float daya)
        {
            var obj = new GameObject(nama, typeof(Light));
            obj.transform.SetParent(stage.transform, false);
            obj.transform.localPosition = posisi;
            var lampu = obj.GetComponent<Light>();
            lampu.type = LightType.Point;
            lampu.range = 12f;
            lampu.intensity = daya;
            lampu.cullingMask = 1 << Layer;
            lampu.shadows = LightShadows.None;
        }

        private void RenderSelesai(ScriptableRenderContext ctx, Camera rendered)
        {
            if (rendered == previewCamera && previewCamera != null)
                previewCamera.enabled = false;
        }

        private void RenderSelesaiBuiltIn(Camera rendered)
        {
            if (rendered == previewCamera && previewCamera != null)
                previewCamera.enabled = false;
        }

        private void LateUpdate()
        {
            if (target != null && !target.IsCreated() && target.Create() &&
                previewCamera != null)
                previewCamera.enabled = true;
        }

        private void OnEnable()
        {
            if (stage != null) stage.SetActive(true);
            if (previewCamera != null) previewCamera.enabled = true;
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
            RenderPipelineManager.endCameraRendering -= RenderSelesai;
            Camera.onPostRender -= RenderSelesaiBuiltIn;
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
            if (material != null)
                foreach (var m in material)
                    if (m != null) Destroy(m);
            material = null;
            visual = null;
            if (stage != null) Destroy(stage);
            stage = null;
            previewCamera = null;
        }
    }
}