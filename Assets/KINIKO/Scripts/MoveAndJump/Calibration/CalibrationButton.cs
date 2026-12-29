using Kiniko.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kiniko.UI
{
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

        private CalibrationButtonUI tombolUI;
        private bool sudahMulai;

        private void Awake()
        {
            tombolUI = new CalibrationButtonUI(
                transform,
                font,
                backgroundTombol,
                warnaBiru,
                Batal,
                MulaiBermain
            );

            tombolUI.PerbaruiTombol(false);
        }

        private void LateUpdate()
        {
            if (sudahMulai) return;

            if (heightCalibration == null)
                heightCalibration = HeightCalibration.Instance;

            bool siap = heightCalibration != null &&
                        heightCalibration.isActiveAndEnabled &&
                        heightCalibration.Selesai;

            tombolUI.PerbaruiTombol(siap);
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
            if (sudahMulai || heightCalibration == null ||
                !heightCalibration.isActiveAndEnabled || !heightCalibration.Selesai)
                return;

            sudahMulai = true;
            heightCalibration.enabled = false;
            tombolUI.Sembunyikan();
            onMulaiBermain.Invoke();
        }
    }
}