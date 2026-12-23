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

    [SerializeField]
    private GameObject modelBubble;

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

            // Menghubungkan tombol Mulai Bermain secara otomatis.
            startButton.onClick.RemoveListener(StartGame);
            startButton.onClick.AddListener(StartGame);
        }

        UpdateButton();

        SetStatus("Angkat salah satu tangan.");
    }

    private void OnDisable()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartGame);
        }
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
        if (!isActiveAndEnabled || !IsCalibrated || handTracker == null)
            return;

        if (!handTracker.TryGetTracking(
                out int detectedHands,
                out double stableSeconds) ||
            detectedHands == 0 ||
            stableSeconds < requiredStableTime)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("[KINIKO] BubbleGrabCanvas tidak ditemukan.");
            return;
        }

        // Membuat GameplayPanel secara otomatis.
        if (gameplayPanel == null)
        {
            gameplayPanel = new GameObject(
                "GameplayPanel",
                typeof(RectTransform)
            );

            gameplayPanel.SetActive(false);
            gameplayPanel.transform.SetParent(canvas.transform, false);

            RectTransform rect =
                gameplayPanel.GetComponent<RectTransform>();

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        gameplayPanel.SetActive(false);

        // Ambil atau tambahkan komponen gameplay.
        var demo =
            gameplayPanel.GetComponent<Kiniko.Gameplay.BubbleGrabDemo>();

        if (demo == null)
        {
            demo = gameplayPanel.AddComponent<Kiniko.Gameplay.BubbleGrabDemo>();
        }

        demo.ModelBubble = modelBubble;

        Image background = gameplayPanel.GetComponent<Image>();

        if (background != null)
            background.enabled = false;

        gameplayPanel.transform.SetAsLastSibling();
        gameplayPanel.SetActive(true);
        gameObject.SetActive(false);

        Debug.Log("[KINIKO] Bubble Grab gameplay started!");
    }
}