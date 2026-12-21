using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Shared native camera reader, also used by LogitechImageSource.
public sealed class LogitechCameraFeed
{
    public const string DefaultCameraId = "103";
    public const int Width = 640, Height = 480;
    public Texture2D Texture { get; private set; }
    public string Status { get; private set; } = "Idle";
    public bool Ready { get; private set; }
    public int Frames { get; private set; }
    private AndroidJavaObject bridge;
    private byte[] pixels;
    private double fpsWindowStart;
    private int fpsWindowFrames;

    public IEnumerator Open(string cameraId)
    {
        Close();
        Status = "Opening Logitech camera " + cameraId;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                if (Time.realtimeSinceStartup >= deadline)
                { Status = "ERROR: Camera permission denied"; Debug.LogError(Status); yield break; }
                yield return null;
            }
        }
        try
        {
            Texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            pixels = new byte[Width * Height * 4];
            bridge = new AndroidJavaObject("com.kiniko.camera.Camera2Bridge");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                bridge.Call("start", activity, cameraId, Width, Height);
        }
        catch (Exception e) { Status = "ERROR: " + e.Message; Debug.LogError(Status); Close(); }
        if (bridge == null) yield break;
        float timeout = Time.realtimeSinceStartup + 20f;
        while (!Ready && !Status.StartsWith("ERROR:"))
        {
            Poll();
            if (Ready || Status.StartsWith("ERROR:")) break;
            if (Time.realtimeSinceStartup >= timeout)
            { Status = "ERROR: No Camera2 frames within 20 seconds"; break; }
            yield return null;
        }
        if (!Ready) { Debug.LogError("[LogitechCamera2] " + Status); Close(); }
#else
        Status = "Build to Android to test Camera2";
        yield break;
#endif
    }

    public void Poll()
    {
        if (bridge == null || Status.StartsWith("ERROR:")) return;
        try
        {
            Status = bridge.Call<string>("getStatus");
            if (Status.StartsWith("ERROR:")) { Debug.LogError("[LogitechCamera2] " + Status); Ready = false; return; }
            sbyte[] frame = bridge.Call<sbyte[]>("takeFrame");
            if (frame == null || frame.Length == 0) return;
            if (frame.Length != pixels.Length) throw new Exception("Unexpected frame length: " + frame.Length);
            Buffer.BlockCopy(frame, 0, pixels, 0, pixels.Length);
            Texture.LoadRawTextureData(pixels);
            Texture.Apply(false, false);
            Frames++;
            double now = Time.realtimeSinceStartupAsDouble;

            if (fpsWindowStart == 0)
            {
                fpsWindowStart = now;
            }

            fpsWindowFrames++;

            double elapsed = now - fpsWindowStart;

            if (elapsed >= 3.0)
            {
                Debug.Log(
                    $"[KINIKO] Camera FPS: {fpsWindowFrames / elapsed:F1}"
                );

                fpsWindowFrames = 0;
                fpsWindowStart = now;
            }
            if (!Ready) Debug.Log("[LogitechCamera2] SUCCESS: First frame received in Unity");
            Ready = true;
        }
        catch (Exception e) { Status = "ERROR: " + e.Message; Ready = false; Debug.LogError(Status); }
    }

    public void Close()
    {
        if (bridge != null)
        {
            try { bridge.Call("stop"); } catch (Exception e) { Debug.LogWarning(e.Message); }
            bridge.Dispose(); bridge = null;
        }
        if (Texture != null) UnityEngine.Object.Destroy(Texture);
        Texture = null; 
        pixels = null; 
        Ready = false; 
        Frames = 0; 
        fpsWindowStart = 0;
        fpsWindowFrames = 0;
    }
}

public class Camera2Preview : MonoBehaviour
{
    [SerializeField] private string cameraId = LogitechCameraFeed.DefaultCameraId;
    private readonly LogitechCameraFeed feed = new LogitechCameraFeed();
    private Coroutine opening;
    private bool started;

    private void OnEnable() { Begin(); }
    private void Begin() { if (opening == null) opening = StartCoroutine(OpenCamera()); }
    private IEnumerator OpenCamera()
    {
        yield return feed.Open(cameraId);
        opening = null;
        started = feed.Ready;
    }
    private void Update() { if (started) feed.Poll(); }
    private void OnDisable() { StopFeed(); }
    private void OnApplicationPause(bool pause)
    {
        // Do not interrupt the initial permission dialog.
        if (pause && started) StopFeed();
        else if (!pause && isActiveAndEnabled && !started && opening == null) Begin();
    }
    private void StopFeed()
    {
        if (opening != null) { StopCoroutine(opening); opening = null; }
        started = false; feed.Close();
    }
    private void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        var style = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true };
        GUI.Box(new Rect(10, 10, 1260, 700), "");
        GUI.Label(new Rect(25, 20, 1230, 82),
            "LOGITECH CAMERA2 | ID " + cameraId + "\n" + feed.Status + " | Frames: " + feed.Frames, style);
        if (feed.Ready && feed.Texture != null)
            GUI.DrawTexture(new Rect(20, 105, 1240, 600), feed.Texture, ScaleMode.ScaleToFit);
    }
}
