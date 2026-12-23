using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mediapipe.Unity.Sample.HandLandmarkDetection;

public class BubbleGrabCalibration : MonoBehaviour
{
    [Header("Tracking")]
    [SerializeField]
    private BubbleGrabHandLandmarkerRunner handTracker;

    [Header("Calibration UI")]
    [SerializeField]
    private TMP_Text calibrationStatus;

    [SerializeField]
    private Button startButton;

    [Header("Button Text Colors")]
    [SerializeField]
    private Color disabledTextColor = new Color32(23, 101, 154, 255);

    [SerializeField]
    private Color enabledTextColor = Color.white;

    [Header("Calibration Settings")]
    [SerializeField, Min(0.1f)]
    private float requiredStableTime = 1.5f;

    [Header("Gameplay")]
    [SerializeField]
    private GameObject gameplayPanel;

    private double enabledAt;
    private TMP_Text startButtonText;

    public bool IsCalibrated { get; private set; }

    private void OnEnable()
    {
        enabledAt = Time.realtimeSinceStartupAsDouble;

        IsCalibrated = false;

        // Mengambil komponen tulisan pada tombol Mulai Bermain
        if (startButton != null)
        {
            startButtonText =
                startButton.GetComponentInChildren<TMP_Text>(true);
        }

        UpdateButton();

        SetStatus("Angkat salah satu tangan.");
    }

    private void Update()
    {
        if (handTracker == null)
        {
            IsCalibrated = false;

            SetStatus("Hand tracker belum terhubung.");

            UpdateButton();
            return;
        }

        bool hasTracking = handTracker.TryGetTracking(
            out int detectedHands,
            out double stableSeconds
        );

        if (!hasTracking || detectedHands == 0)
        {
            IsCalibrated = false;

            SetStatus("Angkat salah satu tangan.");
        }
        else
        {
            double elapsed =
                Time.realtimeSinceStartupAsDouble - enabledAt;

            double duration =
                System.Math.Min(stableSeconds, elapsed);

            IsCalibrated = duration >= requiredStableTime;

            if (IsCalibrated)
            {
                SetStatus("Kalibrasi berhasil!");
            }
            else
            {
                SetStatus("Tahan posisi tangan...");
            }
        }

        UpdateButton();
    }

    private void SetStatus(string message)
    {
        if (calibrationStatus != null &&
            calibrationStatus.text != message)
        {
            calibrationStatus.text = message;
        }
    }

    private void UpdateButton()
    {
        if (startButton == null)
            return;

        // Mengatur apakah tombol dapat ditekan
        if (startButton.interactable != IsCalibrated)
        {
            startButton.interactable = IsCalibrated;
        }

        // Mengatur warna tulisan berdasarkan status kalibrasi
        if (startButtonText != null)
        {
            Color targetColor = IsCalibrated
                ? enabledTextColor
                : disabledTextColor;

            if (startButtonText.color != targetColor)
            {
                startButtonText.color = targetColor;
            }
        }
    }

    // Tombol Batal: kembali langsung ke menu pemilihan permainan.
    public void CancelCalibration()
    {
        Kiniko.UI.MainMenuController.ReturnToModeSelect();
    }

    public void StartGame()
    {
        if (!IsCalibrated || handTracker == null)
            return;

        if (!handTracker.TryGetTracking(
                out int detectedHands,
                out double stableSeconds) ||
            detectedHands == 0 ||
            stableSeconds < requiredStableTime)
        {
            return;
        }

        Debug.Log("[KINIKO] Bubble Grab calibration successful!");

        if (gameplayPanel != null)
        {
            gameplayPanel.SetActive(true);
            gameObject.SetActive(false);
        }
        else
        {
            Debug.Log("[KINIKO] GameplayPanel belum disiapkan.");
        }
    }
}