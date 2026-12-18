using System.Collections.Generic;

namespace WuWaVR.Manager
{
    public static class CaptureAvailability
    {
        // This checks packaged capabilities only. The recorder checks the live
        // process/session; a registered runtime is not proof of capture support.
        // SteamVR is the only capture source: OpenXR Simulator recording is not included.
        public static bool HasSource(Dictionary<string, object> status, string source)
        {
            var recording = Json.Child(status, "recording");
            if (!Json.Flag(recording, "available")) return false;
            var sources = Json.Child(recording, "sources");
            return (source == "steamvr" || source == "auto") && Json.Flag(sources, "steamvr");
        }
    }
}
