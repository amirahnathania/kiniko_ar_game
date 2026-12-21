using System;
using System.Collections;
using UnityEngine;

namespace Mediapipe.Unity
{
    // Compatible with the Homuler sample's WebCamSource/ImageSource contract.
    // Subclassing WebCamSource keeps the existing ImageSourceProvider WebCamera selection.
    public sealed class LogitechImageSource : WebCamSource
    {
        private readonly LogitechCameraFeed feed = new LogitechCameraFeed();
        private readonly string cameraId;
        private bool paused;
        private static readonly ResolutionStruct[] Sizes = {
            new ResolutionStruct(LogitechCameraFeed.Width, LogitechCameraFeed.Height, 30)
        };
        public LogitechImageSource(string id = LogitechCameraFeed.DefaultCameraId)
            : base(LogitechCameraFeed.Width, Sizes)
        {
            cameraId = id;
            resolution = Sizes[0];
        }
        public override string sourceName => "Logitech (Camera2 " + cameraId + ")";
        public override string[] sourceCandidateNames => new[] { sourceName };
        public override ResolutionStruct[] availableResolutions => Sizes;
        public override int textureWidth => LogitechCameraFeed.Width;
        public override int textureHeight => LogitechCameraFeed.Height;
        public override bool isPrepared => feed.Ready;
        public override bool isPlaying => feed.Ready && !paused;
        public override bool isFrontFacing => true;
        public override bool isVerticallyFlipped => false;
        public override RotationAngle rotation => RotationAngle.Rotation0;
        public override void SelectSource(int sourceId)
        {
            if (sourceId != 0) throw new ArgumentOutOfRangeException(nameof(sourceId));
        }
        public override IEnumerator Play()
        {
            paused = false;

            // Reuse the existing camera session if already active.
            if (feed.Ready)
            {
                Debug.Log("[KINIKO] Reusing active Camera2 session");
                yield break;
            }

            yield return feed.Open(cameraId);
        }
        public override IEnumerator Resume()
        {
            if (!feed.Ready) { yield return Play(); }
            paused = false;
        }
        // Pause consumption, keeping the existing texture and native session alive.
        public override void Pause() { paused = true; }
        public override void Stop() { paused = false; feed.Close(); }
        public override Texture GetCurrentTexture()
        {
            if (!paused) feed.Poll();
            return feed.Texture;
        }
    }
}
