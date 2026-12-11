using System;
using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    /// <summary>
    /// Ensures Unity batchmode/CI runs disable the MCP SignalR client so PlayMode tests do not hang waiting for auth.
    /// </summary>
    [InitializeOnLoad]
    public static class DarklightBatchmodeMcpGuard
    {
        static DarklightBatchmodeMcpGuard()
        {
            if (Application.isBatchMode && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("UNITY_MCP_DISABLE")))
            {
                Environment.SetEnvironmentVariable("UNITY_MCP_DISABLE", "1");
            }
        }
    }
}
