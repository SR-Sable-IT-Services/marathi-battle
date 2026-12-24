using System.Collections.Generic;
using System.Linq;
using GanimiKava.Core;
using UnityEngine;

namespace GanimiKava.Services
{
    public sealed class DebugLogAnalytics : IAnalytics
    {
        public void Log(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            var details = parameters == null ? "" : string.Join(", ", parameters.Select(p => $"{p.Key}={p.Value}"));
            Debug.Log($"[analytics] {eventName} {details}");
        }
    }
}
