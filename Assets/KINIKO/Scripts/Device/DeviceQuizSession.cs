using System.Collections.Generic;
using UnityEngine;

namespace Kiniko.Device
{
    public sealed class DeviceQuizSet
    {
        public string Id;
        public string Title;
        public string ModeId;
        public DeviceQuizQuestion[] Questions;
    }

    public sealed class DeviceQuizQuestion
    {
        public string Text;
        public Sprite Image;
        public string[] Answers;
        public Sprite[] AnswerImages;
        public int CorrectIndex;
        public int TimeDuration;
    }

    public static class DeviceQuizSession
    {
        private static readonly List<Object> runtimeAssets = new List<Object>();

        public static DeviceQuizSet Current { get; private set; }

        internal static void SetCurrent(
            DeviceQuizSet quizSet,
            List<Object> assets)
        {
            Clear();
            Current = quizSet;
            if (assets != null) runtimeAssets.AddRange(assets);
        }

        public static void Clear()
        {
            Current = null;
            for (int i = runtimeAssets.Count - 1; i >= 0; i--)
            {
                if (runtimeAssets[i] != null) Object.Destroy(runtimeAssets[i]);
            }
            runtimeAssets.Clear();
        }
    }
}
