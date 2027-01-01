using System.Collections;
using Kiniko.UI;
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

    [Header("Tombol Kalibrasi Reusable")]
    [SerializeField] private TMP_FontAsset fontTombol;
    [SerializeField] private Sprite backgroundTombol;
    [SerializeField] private Color warnaBiru = new Color32(23, 121, 189, 255);

    [Header("Tombol Lama (Opsional)")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button cancelButton;

    [Header("Calibration Settings")]
    [SerializeField, Min(0.1f)]
    private float requiredStableTime = 1.5f;

    [Header("Gameplay")]
    [SerializeField]
    private GameObject gameplayPanel;

    [SerializeField]
    private GameObject modelBubble;

    [SerializeField]
    private Material materialBubble;

    [Header("Audio Bubble Grab")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip correctAnswerSound;
    [SerializeField] private AudioClip wrongAnswerSound;
    [SerializeField] private AudioClip calibrationSuccessSound;

    private AudioSource calibrationAudioSource;
    private bool suaraKalibrasiSudahDiputar;

    [Header("Font Opsi Jawaban")]
    [SerializeField] private TMP_FontAsset fontJawaban;

    [Header("Countdown")]
    [SerializeField, Min(1)] private int durasiCountdown = 3;
    [SerializeField] private CountdownHeaderUI headerCountdown;
    [SerializeField] private TMP_FontAsset fontCountdown;
    [SerializeField] private RectTransform areaWebcamCountdown;

    [Header("Countdown Gameplay")]
    [SerializeField] private AudioClip suaraCountdownGameplay;
    [SerializeField] private CountdownHeaderUI headerCountdownGameplay;

    private const float BatasBawahHeader = .78f;
    private const float MarginHorizontal = .045f;
    private const float MarginVertikal = .055f;
    private readonly Vector3[] sudutWebcam = new Vector3[4];

    private bool sedangCountdown;
    private CalibrationHeaderUI headerKalibrasi;
    private CanvasGroup groupKalibrasi;
    private bool groupDisembunyikan;
    private float alphaKalibrasi;
    private bool interaksiKalibrasi, raycastKalibrasi;
    private GameObject canvasCountdown;
    private RectTransform viewportCountdown;
    private TextMeshProUGUI teksCountdown;
    private Material materialCountdown;

    private double enabledAt;
    private CalibrationButtonUI tombolUI;
    private RectTransform areaTombol;

    public bool IsCalibrated { get; private set; }

    private void Awake()
    {
        // Sembunyikan tombol lama agar tidak muncul dua kali.
        // Referensi Start Button yang sudah ada di scene tetap digunakan.
        if (startButton == null)
            startButton = transform.Find("StartButton")?.GetComponent<Button>();

        if (cancelButton == null)
            cancelButton = transform.Find("CancelButton")?.GetComponent<Button>();

        if (startButton != null && startButton.gameObject != gameObject)
            startButton.gameObject.SetActive(false);

        if (cancelButton != null && cancelButton.gameObject != gameObject)
            cancelButton.gameObject.SetActive(false);

        // Wadah penuh CalibrationPanel: posisi tombol mengikuti komponen bersama.
        // Wadah dapat ditampilkan lagi tanpa membuat ulang tombol saat kalibrasi ulang.
        areaTombol = BuatRect("AreaTombolKalibrasi", transform,
            Vector2.zero, Vector2.one);

        tombolUI = new CalibrationButtonUI(
            areaTombol,
            fontTombol != null ? fontTombol : fontCountdown,
            backgroundTombol,
            warnaBiru,
            CancelCalibration,
            StartGame
        );

        tombolUI.PerbaruiTombol(false);
        calibrationAudioSource = gameObject.AddComponent<AudioSource>();
        calibrationAudioSource.playOnAwake = false;
        calibrationAudioSource.loop = false;
        calibrationAudioSource.spatialBlend = 0f;
        calibrationAudioSource.volume = 1f;
    }

    private void OnEnable()
    {
        enabledAt = Time.realtimeSinceStartupAsDouble;
        sedangCountdown = false;
        suaraKalibrasiSudahDiputar = false;

        headerKalibrasi = GetComponent<CalibrationHeaderUI>();
        if (headerCountdown == null)
            headerCountdown = GetComponent<CountdownHeaderUI>();

        if (headerKalibrasi != null)
        {
            headerKalibrasi.AturMode(CalibrationHeaderUI.ModeKalibrasi.BubbleGrab);
            headerKalibrasi.Tampilkan();
        }

        IsCalibrated = false;

        if (areaTombol != null)
            areaTombol.gameObject.SetActive(true);

        UpdateButton();

        SetStatus("Angkat salah satu tangan.");
        
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        sedangCountdown = false;
        BersihkanCountdown();

        if (areaTombol != null)
            areaTombol.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (sedangCountdown) return;

        if (handTracker == null)
        {
            IsCalibrated = false;

            suaraKalibrasiSudahDiputar = false;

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
            suaraKalibrasiSudahDiputar = false;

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

                if (!suaraKalibrasiSudahDiputar &&
                    calibrationSuccessSound != null &&
                    calibrationAudioSource != null)
                {
                    calibrationAudioSource.PlayOneShot(calibrationSuccessSound);
                    suaraKalibrasiSudahDiputar = true;
                }
            }
            else
            {
                suaraKalibrasiSudahDiputar = false;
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
        // Warna dan status tombol dikelola komponen yang sama dengan Move and Jump.
        tombolUI?.PerbaruiTombol(IsCalibrated && !sedangCountdown);
    }

    // Tombol Batal: kembali langsung ke menu pemilihan permainan.
    public void CancelCalibration()
    {
        if (!isActiveAndEnabled || sedangCountdown)
            return;

        Kiniko.UI.MainMenuController.ReturnToModeSelect();
    }

    public void StartGame()
    {
        if (sedangCountdown || !isActiveAndEnabled ||
            !IsCalibrated || handTracker == null)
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
        demo.MaterialBubble = materialBubble;
        demo.FontJawaban = fontJawaban;

        demo.AturAudio(
            backgroundMusic,
            correctAnswerSound,
            wrongAnswerSound
        );

        Image background = gameplayPanel.GetComponent<Image>();

        if (background != null)
            background.enabled = false;

        gameplayPanel.transform.SetAsLastSibling();

        // Gameplay tetap nonaktif: timer dan musik belum dimulai.
        // Cegah tombol ditekan dua kali selama countdown.
        sedangCountdown = true;
        UpdateButton();

        if (areaTombol != null)
            areaTombol.gameObject.SetActive(false);

        StartCoroutine(JalankanCountdown());
    }

    private IEnumerator JalankanCountdown()
    {
        // Sembunyikan UI lama, tetapi biarkan CalibrationPanel dan coroutine aktif.
        SembunyikanIsiKalibrasi();

        if (headerCountdown != null)
            headerCountdown.Tampilkan();
        else if (headerKalibrasi != null)
            headerKalibrasi.TampilkanJudul("Bubble Grab");
        else
            Debug.LogWarning("[KINIKO] Tambahkan CalibrationHeaderUI dan CountdownHeaderUI pada CalibrationPanel.", this);

        BuatTampilanCountdown();
        BunyikanCountdownAwal();

        for (int angka = Mathf.Max(1, durasiCountdown); angka > 0; angka--)
        {
            teksCountdown.text = angka.ToString();
            yield return new WaitForSecondsRealtime(1f);
        }

        // Hilangkan angka dan header countdown sebelum gameplay muncul.
        BersihkanCountdown();

        if (gameplayPanel == null)
        {
            sedangCountdown = false;
            if (headerKalibrasi != null)
            {
                headerKalibrasi.AturMode(CalibrationHeaderUI.ModeKalibrasi.BubbleGrab);
                headerKalibrasi.Tampilkan();
            }
            if (areaTombol != null)
                areaTombol.gameObject.SetActive(true);

            UpdateButton();
            Debug.LogError("[KINIKO] GameplayPanel tidak ditemukan setelah countdown.", this);
            yield break;
        }

        gameplayPanel.SetActive(true);
        Debug.Log("[KINIKO] Bubble Grab gameplay started!");
        gameObject.SetActive(false);
    }

    private void BunyikanCountdownAwal()
    {
        if (suaraCountdownGameplay == null)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
            return;

        AudioSource pemutar =
            canvas.gameObject.AddComponent<AudioSource>();

        pemutar.playOnAwake = false;
        pemutar.loop = false;
        pemutar.spatialBlend = 0f;
        pemutar.volume = 0.8f;
        pemutar.clip = suaraCountdownGameplay;
        pemutar.Play();

        Destroy(pemutar, suaraCountdownGameplay.length + 0.2f);
    }

    private void SembunyikanIsiKalibrasi()
    {
        groupKalibrasi = GetComponent<CanvasGroup>();
        if (groupKalibrasi == null)
            groupKalibrasi = gameObject.AddComponent<CanvasGroup>();

        alphaKalibrasi = groupKalibrasi.alpha;
        interaksiKalibrasi = groupKalibrasi.interactable;
        raycastKalibrasi = groupKalibrasi.blocksRaycasts;
        groupDisembunyikan = true;

        groupKalibrasi.alpha = 0f;
        groupKalibrasi.interactable = false;
        groupKalibrasi.blocksRaycasts = false;
    }

    private void BuatTampilanCountdown()
    {
        // Desain angka disamakan dengan MoveAndJumpUI:
        // 165, putih, tengah, dan underlay hitam.
        canvasCountdown = new GameObject("CanvasCountdownBubbleGrab",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));

        var canvas = canvasCountdown.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        var scaler = canvasCountdown.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        viewportCountdown = BuatRect("AreaAmanWebcam", canvasCountdown.transform,
            new Vector2(MarginHorizontal, BatasBawahHeader * MarginVertikal),
            new Vector2(1f - MarginHorizontal, BatasBawahHeader * (1f - MarginVertikal)));
        viewportCountdown.gameObject.AddComponent<RectMask2D>();

        var rect = BuatRect("Countdown", viewportCountdown,
            new Vector2(.38f, .35f), new Vector2(.62f, .65f));

        teksCountdown = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (fontCountdown != null) teksCountdown.font = fontCountdown;
        teksCountdown.color = Color.white;
        teksCountdown.alignment = TextAlignmentOptions.Center;
        teksCountdown.fontSize = 165;
        teksCountdown.enableAutoSizing = true;
        teksCountdown.fontSizeMin = 14;
        teksCountdown.fontSizeMax = 165;
        teksCountdown.overflowMode = TextOverflowModes.Ellipsis;
        teksCountdown.raycastTarget = false;

        // Material terpisah agar efek bayangan tidak mengubah font asset bersama.
        if (teksCountdown.fontSharedMaterial != null)
        {
            materialCountdown = new Material(teksCountdown.fontSharedMaterial);
            teksCountdown.fontSharedMaterial = materialCountdown;
            if (materialCountdown.HasProperty("_UnderlayColor"))
            {
                materialCountdown.EnableKeyword("UNDERLAY_ON");
                materialCountdown.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, .8f));
                materialCountdown.SetFloat("_UnderlayOffsetX", .7f);
                materialCountdown.SetFloat("_UnderlayOffsetY", -.7f);
                materialCountdown.SetFloat("_UnderlayDilate", .2f);
                materialCountdown.SetFloat("_UnderlaySoftness", .15f);
                teksCountdown.UpdateMeshPadding();
            }
        }

        Canvas.ForceUpdateCanvases();
        SesuaikanAreaCountdown();
    }

    private void LateUpdate()
    {
        if (sedangCountdown) SesuaikanAreaCountdown();
    }

    private void SesuaikanAreaCountdown()
    {
        if (viewportCountdown == null || Screen.width < 2 || Screen.height < 2)
            return;

        Rect layar = new Rect(0f, 0f, Screen.width, Screen.height);
        Rect bawahHeader = new Rect(0f, 0f, Screen.width, Screen.height * BatasBawahHeader);
        Rect area = Irisan(Irisan(layar, Screen.safeArea), bawahHeader);

        if (areaWebcamCountdown != null && areaWebcamCountdown.gameObject.activeInHierarchy)
        {
            var webcamCanvas = areaWebcamCountdown.GetComponentInParent<Canvas>();
            if (webcamCanvas != null) webcamCanvas = webcamCanvas.rootCanvas;

            Camera cam = webcamCanvas != null && webcamCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (webcamCanvas.worldCamera != null ? webcamCanvas.worldCamera : Camera.main)
                : null;

            areaWebcamCountdown.GetWorldCorners(sudutWebcam);

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 sudut in sudutWebcam)
            {
                Vector2 titik = RectTransformUtility.WorldToScreenPoint(cam, sudut);
                min = Vector2.Min(min, titik);
                max = Vector2.Max(max, titik);
            }

            Rect webcam = Irisan(area, Rect.MinMaxRect(min.x, min.y, max.x, max.y));
            if (webcam.width > 2f && webcam.height > 2f)
                area = webcam;
        }

        if (area.width <= 2f || area.height <= 2f) return;

        float mx = area.width * MarginHorizontal;
        float my = area.height * MarginVertikal;

        Vector2 anchorMin = new Vector2(
            (area.xMin + mx) / Screen.width, (area.yMin + my) / Screen.height);
        Vector2 anchorMax = new Vector2(
            (area.xMax - mx) / Screen.width, (area.yMax - my) / Screen.height);

        if (viewportCountdown.anchorMin != anchorMin || viewportCountdown.anchorMax != anchorMax)
        {
            viewportCountdown.anchorMin = anchorMin;
            viewportCountdown.anchorMax = anchorMax;
            viewportCountdown.offsetMin = viewportCountdown.offsetMax = Vector2.zero;
        }
    }

    private static Rect Irisan(Rect a, Rect b)
    {
        float x = Mathf.Max(a.xMin, b.xMin);
        float y = Mathf.Max(a.yMin, b.yMin);
        return new Rect(x, y,
            Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - x),
            Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - y));
    }

    private static RectTransform BuatRect(string nama, Transform induk,
        Vector2 min, Vector2 max)
    {
        var obj = new GameObject(nama, typeof(RectTransform));
        obj.transform.SetParent(induk, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private void BersihkanCountdown()
    {
        if (headerCountdown != null)
            headerCountdown.Sembunyikan();
        else if (headerKalibrasi != null)
            headerKalibrasi.Sembunyikan();

        if (canvasCountdown != null)
        {
            canvasCountdown.SetActive(false);
            Destroy(canvasCountdown);
        }
        if (materialCountdown != null) Destroy(materialCountdown);
        canvasCountdown = null;
        viewportCountdown = null;
        teksCountdown = null;
        materialCountdown = null;

        if (groupDisembunyikan && groupKalibrasi != null)
        {
            groupKalibrasi.alpha = alphaKalibrasi;
            groupKalibrasi.interactable = interaksiKalibrasi;
            groupKalibrasi.blocksRaycasts = raycastKalibrasi;
        }
        groupDisembunyikan = false;
    }

    private void OnDestroy()
    {
        BersihkanCountdown();
    }
}