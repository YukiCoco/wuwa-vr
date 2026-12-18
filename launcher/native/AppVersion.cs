using System.Linq;
using System.Reflection;

namespace WuWaVR.Manager
{
    // The app's own version, from AssemblyInfo. There is no app update: a newer launcher is a new Setup.
    public static class AppVersion
    {
        public static readonly string Current = typeof(AppVersion).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .OfType<AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "0.0.0";
    }
}
