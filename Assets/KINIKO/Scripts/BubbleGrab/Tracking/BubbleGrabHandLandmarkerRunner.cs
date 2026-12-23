using System.Collections;
using Mediapipe.Tasks.Vision.HandLandmarker;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
    public class BubbleGrabHandLandmarkerRunner
        : HandLandmarkerRunner
    {
        [SerializeField]
        private HandLandmarkerResultAnnotationController
            _bubbleGrabAnnotationController;

        private Experimental.TextureFramePool
            _bubbleGrabTextureFramePool;

        private readonly object _trackingLock = new object();

        private bool _acceptTracking;
        private int _detectedHands;
        private double _stableSince = -1;
        private double _lastReport = -1;

        private const double TrackingTimeout = 0.5;

        private static double ClockNow()
        {
            return
                (double)System.Diagnostics.Stopwatch.GetTimestamp()
                / System.Diagnostics.Stopwatch.Frequency;
        }

        private void ResetTracking(bool accept)
        {
            lock (_trackingLock)
            {
                _acceptTracking = accept;
                _detectedHands = 0;
                _stableSince = -1;
                _lastReport = -1;
            }
        }

        private void RecordTracking(HandLandmarkerResult result)
        {
            int count = result.handLandmarks?.Count ?? 0;

            lock (_trackingLock)
            {
                if (!_acceptTracking)
                    return;

                double now = ClockNow();

                if (count == 0)
                {
                    _stableSince = -1;
                }
                else if (
                    _detectedHands == 0 ||
                    _lastReport < 0 ||
                    now - _lastReport > TrackingTimeout)
                {
                    _stableSince = now;
                }

                _detectedHands = count;
                _lastReport = now;

                global::Kiniko.Gameplay.BubbleGrabDemo.TerimaTangan(result);
            }
        }

        public bool TryGetTracking(
            out int detectedHands,
            out double stableSeconds)
        {
            lock (_trackingLock)
            {
                detectedHands = 0;
                stableSeconds = 0;

                if (
                    !_acceptTracking ||
                    _lastReport < 0 ||
                    ClockNow() - _lastReport > TrackingTimeout)
                {
                    return false;
                }

                detectedHands = _detectedHands;

                if (_stableSince >= 0)
                {
                    stableSeconds =
                        _lastReport - _stableSince;
                }

                return true;
            }
        }

        public override void Stop()
        {
            ResetTracking(false);

            base.Stop();

            _bubbleGrabTextureFramePool?.Dispose();
            _bubbleGrabTextureFramePool = null;
        }

        protected override IEnumerator Run()
        {
            ResetTracking(true);

            Debug.Log("[KINIKO] Bubble Grab tracking started");

            Debug.Log($"Delegate = {config.Delegate}");
            Debug.Log($"Image Read Mode = {config.ImageReadMode}");
            Debug.Log($"Running Mode = {config.RunningMode}");
            Debug.Log($"NumHands = {config.NumHands}");

            Debug.Log(
                $"MinHandDetectionConfidence = " +
                $"{config.MinHandDetectionConfidence}");

            Debug.Log(
                $"MinHandPresenceConfidence = " +
                $"{config.MinHandPresenceConfidence}");

            Debug.Log(
                $"MinTrackingConfidence = " +
                $"{config.MinTrackingConfidence}");

            if (_bubbleGrabAnnotationController == null)
            {
                Debug.LogError(
                    "[KINIKO] Annotation Controller belum dihubungkan.");

                yield break;
            }

            yield return AssetLoader.PrepareAssetAsync(
                config.ModelPath
            );

            var options = config.GetHandLandmarkerOptions(
                config.RunningMode ==
                Tasks.Vision.Core.RunningMode.LIVE_STREAM
                    ? OnHandLandmarkDetectionOutput
                    : null
            );

            taskApi = HandLandmarker.CreateFromOptions(
                options,
                GpuManager.GpuResources
            );

            var imageSource = ImageSourceProvider.ImageSource;

            yield return imageSource.Play();

            if (!imageSource.isPrepared)
            {
                Debug.LogError(
                    "[KINIKO] Failed to start ImageSource."
                );

                yield break;
            }

            _bubbleGrabTextureFramePool =
                new Experimental.TextureFramePool(
                    imageSource.textureWidth,
                    imageSource.textureHeight,
                    TextureFormat.RGBA32,
                    10
                );

            screen.Initialize(imageSource);

            SetupAnnotationController(
                _bubbleGrabAnnotationController,
                imageSource
            );

            var transformationOptions =
                imageSource.GetTransformationOptions();

            var flipHorizontally =
                transformationOptions.flipHorizontally;

            var flipVertically =
                transformationOptions.flipVertically;

            var imageProcessingOptions =
                new Tasks.Vision.Core.ImageProcessingOptions(
                    rotationDegrees:
                    (int)transformationOptions.rotationAngle
                );

            AsyncGPUReadbackRequest req = default;

            var waitUntilReqDone =
                new WaitUntil(() => req.done);

            var waitForEndOfFrame =
                new WaitForEndOfFrame();

            var result =
                HandLandmarkerResult.Alloc(options.numHands);

            var canUseGpuImage =
                SystemInfo.graphicsDeviceType ==
                GraphicsDeviceType.OpenGLES3 &&
                GpuManager.GpuResources != null;

            using var glContext =
                canUseGpuImage
                    ? GpuManager.GetGlContext()
                    : null;

            while (true)
            {
                if (isPaused)
                {
                    yield return new WaitWhile(
                        () => isPaused
                    );
                }

                if (!_bubbleGrabTextureFramePool
                    .TryGetTextureFrame(out var textureFrame))
                {
                    yield return waitForEndOfFrame;
                    continue;
                }

                Image image;

                switch (config.ImageReadMode)
                {
                    case ImageReadMode.GPU:

                        if (!canUseGpuImage)
                        {
                            throw new System.Exception(
                                "ImageReadMode.GPU is not supported"
                            );
                        }

                        textureFrame.ReadTextureOnGPU(
                            imageSource.GetCurrentTexture(),
                            flipHorizontally,
                            flipVertically
                        );

                        image =
                            textureFrame.BuildGPUImage(glContext);

                        yield return waitForEndOfFrame;

                        break;

                    case ImageReadMode.CPU:

                        yield return waitForEndOfFrame;

                        textureFrame.ReadTextureOnCPU(
                            imageSource.GetCurrentTexture(),
                            flipHorizontally,
                            flipVertically
                        );

                        image = textureFrame.BuildCPUImage();

                        textureFrame.Release();

                        break;

                    case ImageReadMode.CPUAsync:
                    default:

                        req = textureFrame.ReadTextureAsync(
                            imageSource.GetCurrentTexture(),
                            flipHorizontally,
                            flipVertically
                        );

                        yield return waitUntilReqDone;

                        if (req.hasError)
                        {
                            Debug.LogWarning(
                                "[KINIKO] Failed to read texture."
                            );

                            textureFrame.Release();
                            continue;
                        }

                        image = textureFrame.BuildCPUImage();

                        textureFrame.Release();

                        break;
                }

                switch (taskApi.runningMode)
                {
                    case Tasks.Vision.Core.RunningMode.IMAGE:

                        if (taskApi.TryDetect(
                            image,
                            imageProcessingOptions,
                            ref result))
                        {
                            RecordTracking(result);

                            _bubbleGrabAnnotationController
                                .DrawNow(result);
                        }
                        else
                        {
                            RecordTracking(default);

                            _bubbleGrabAnnotationController
                                .DrawNow(default);
                        }

                        break;

                    case Tasks.Vision.Core.RunningMode.VIDEO:

                        if (taskApi.TryDetectForVideo(
                            image,
                            GetCurrentTimestampMillisec(),
                            imageProcessingOptions,
                            ref result))
                        {
                            RecordTracking(result);

                            _bubbleGrabAnnotationController
                                .DrawNow(result);
                        }
                        else
                        {
                            RecordTracking(default);

                            _bubbleGrabAnnotationController
                                .DrawNow(default);
                        }

                        break;

                    case Tasks.Vision.Core.RunningMode.LIVE_STREAM:

                        taskApi.DetectAsync(
                            image,
                            GetCurrentTimestampMillisec(),
                            imageProcessingOptions
                        );

                        break;
                }
            }
        }

        private void OnHandLandmarkDetectionOutput(
            HandLandmarkerResult result,
            Image image,
            long timestamp)
        {
            RecordTracking(result);

            _bubbleGrabAnnotationController.DrawLater(result);
        }
    }
}