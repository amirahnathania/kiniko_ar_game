using Kiniko.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kiniko.UI
{
    // Pasang pada Canvas khusus UI kalibrasi di scene MoveAndJump.
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(GraphicRaycaster))]
    public class CalibrationUI : MonoBehaviour
    {
        [Header("Referensi")]
        [SerializeField] private HeightCalibration heightCalibration;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite backgroundTombol;

        [Header("Tampilan")]
        [SerializeField] private Color warnaBiru = new Color32(23, 121, 189, 255);

        [Header("Navigasi")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private UnityEvent onMulaiBermain = new UnityEvent();

        private GameObject panel;
        private Button tombolMulai;
        private Image gambarMulai;
        private TextMeshProUGUI teksMulai;
        private bool sudahMulai;

        private void Awake()
        {
            BuatPanel();
            PerbaruiTombol(false);
        }

        private void LateUpdate()
        {
            if (sudahMulai) return;

            if (heightCalibration == null)
                heightCalibration = HeightCalibration.Instance;

            bool siap = heightCalibration != null &&
                        heightCalibration.isActiveAndEnabled &&
                        heightCalibration.Selesai;

            PerbaruiTombol(siap);
        }

        private void BuatPanel()
        {
            panel = new GameObject("PanelTombolKalibrasi", typeof(RectTransform));
            panel.transform.SetParent(transform, false);

            // Posisi bawah-tengah, mengikuti ukuran Canvas.
            AturRect((RectTransform)panel.transform,
                new Vector2(0.31f, 0.17f), new Vector2(0.69f, 0.25f));

            Button tombolBatal = BuatTombol(
                "Batal", new Vector2(0f, 0f), new Vector2(0.485f, 1f),
                out Image gambarBatal, out TextMeshProUGUI teksBatal);

            gambarBatal.color = Color.white;
            teksBatal.color = warnaBiru;
            tombolBatal.onClick.AddListener(Batal);

            tombolMulai = BuatTombol(
                "Mulai Bermain", new Vector2(0.515f, 0f), new Vector2(1f, 1f),
                out gambarMulai, out teksMulai);

            tombolMulai.onClick.AddListener(MulaiBermain);
            panel.transform.SetAsLastSibling();
        }

        private Button BuatTombol(string judul, Vector2 min, Vector2 max,
            out Image gambar, out TextMeshProUGUI teks)
        {
            GameObject go = new GameObject(judul,
                typeof(RectTransform), typeof(Image), typeof(Button));

            go.transform.SetParent(panel.transform, false);
            AturRect((RectTransform)go.transform, min, max);

            gambar = go.GetComponent<Image>();
            gambar.color = Color.white;

            if (backgroundTombol != null)
            {
                gambar.sprite = backgroundTombol;
                gambar.type = backgroundTombol.border.sqrMagnitude > 0f
                    ? Image.Type.Sliced : Image.Type.Simple;
            }

            Button tombol = go.GetComponent<Button>();
            tombol.targetGraphic = gambar;

            // Jangan ubah warna menjadi abu-abu ketika interactable = false.
            tombol.transition = Selectable.Transition.None;

            GameObject label = new GameObject("Text", typeof(RectTransform),
                typeof(TextMeshProUGUI));

            label.transform.SetParent(go.transform, false);
            teks = label.GetComponent<TextMeshProUGUI>();

            AturRect(teks.rectTransform, Vector2.zero, Vector2.one);
            teks.rectTransform.offsetMin = new Vector2(8f, 4f);
            teks.rectTransform.offsetMax = new Vector2(-8f, -4f);

            if (font != null) teks.font = font;

            teks.text = judul;
            teks.alignment = TextAlignmentOptions.Center;
            teks.enableAutoSizing = true;
            teks.fontSizeMin = 16f;
            teks.fontSizeMax = 34f;
            teks.color = warnaBiru;
            teks.raycastTarget = false;

            return tombol;
        }

        private static void AturRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void PerbaruiTombol(bool siap)
        {
            tombolMulai.interactable = siap;
            gambarMulai.color = siap ? warnaBiru : Color.white;
            teksMulai.color = siap ? Color.white : warnaBiru;
        }

        private void Batal()
        {
            if (Application.CanStreamedLevelBeLoaded(mainMenuScene))
                SceneManager.LoadScene(mainMenuScene);
            else
                Debug.LogError($"Scene '{mainMenuScene}' belum terdaftar di Build Settings.");
        }

        private void MulaiBermain()
        {
            // Periksa lagi agar klik tidak lolos jika kalibrasi baru saja direset.
            if (sudahMulai || heightCalibration == null ||
                !heightCalibration.isActiveAndEnabled || !heightCalibration.Selesai)
                return;

            sudahMulai = true;

            // Bekukan hasil kalibrasi. Kotak Cek tetap terlihat.
            // Update dan panel status OnGUI HeightCalibration berhenti.
            heightCalibration.enabled = false;
            panel.SetActive(false);

            // Hubungkan ke Countdown / Gameplay saat script tersebut tersedia.
            onMulaiBermain.Invoke();
        }
    }
}
