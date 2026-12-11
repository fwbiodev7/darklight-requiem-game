using System;
using UnityEngine;

namespace Darklight.Tests.EndToEnd
{
    [Serializable]
    public sealed class DarklightEndToEndOptions
    {
        public int StopAfterChapter = 10;
        public int StopAfterCheckpoint = 4;
        public float TotalTimeoutSeconds = 7200f;
        public float StepTimeoutSeconds = 420f;
        public string EvidenceDirectory;
        public bool CaptureScreenshots = true;
    }

    [Serializable]
    public sealed class DarklightEndToEndEvent
    {
        public string kind, step, message;
        public int chapter, checkpoint;
        public float elapsedSeconds;
        public Vector2 playerPosition;
    }
}

