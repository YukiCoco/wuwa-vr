// SHA-256/TLS download pattern adapted from CircuitLord's RepoClient.cs (MIT).
// Streaming resume, bounded downloads and catalog policy are WuWa-specific.
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

namespace WuWaVR.Manager
{
    // Installs only the versions in the catalog built into the app (catalog.json) and never downloads:
    // there is no network code here. A package comes from beside the app
    // (packages\<id>\WuWa-VR-Launcher.zip), from the cache of an earlier install, or from a ZIP the
    // player chooses. Each must match that catalog's size and SHA-256 exactly.
    public static class RepoClient
    {
        public static Catalog BundledCatalog()
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json"))
            using (var reader = new StreamReader(stream)) { var c = Json.Read<Catalog>(reader.ReadToEnd()); c.Validate(); return c; }
        }
        public static string BundledArchive(Release release, string directory, CancellationToken cancel)
        {
            release.Validate(); cancel.ThrowIfCancellationRequested();
            var path = Paths.Inside(directory, release.id + "/WuWa-VR-Launcher.zip");
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length != release.size || Hash(path) != release.sha256.ToLowerInvariant())
                throw new InvalidDataException("The bundled package failed its checksum. Download a fresh complete bundle.");
            cancel.ThrowIfCancellationRequested();
            return path;
        }
        // A verified package already on this PC: beside the app, then the cache. Null when there is none.
        public static string LocalArchive(Release release, string cache, CancellationToken cancel, string bundledDirectory = null)
        {
            release.Validate(); cancel.ThrowIfCancellationRequested();
            if (!String.IsNullOrEmpty(bundledDirectory))
            {
                var bundled = BundledArchive(release, bundledDirectory, cancel);
                if (bundled != null) return bundled;
            }
            Directory.CreateDirectory(cache); Paths.NoLinks(cache);
            var final = Paths.Inside(cache, release.sha256.ToLowerInvariant() + ".zip"); Paths.NoLinks(final);
            if (!File.Exists(final)) return null;
            cancel.ThrowIfCancellationRequested();
            if (Matches(final, release)) return final;
            File.Delete(final); return null;
        }
        public static bool Matches(string path, Release release)
        {
            return new FileInfo(path).Length == release.size && Hash(path) == release.sha256.ToLowerInvariant();
        }
        // A ZIP the player chose. It must be exactly this release; it is copied into the cache and checked
        // again there, so changing the chosen file afterwards cannot change what gets installed.
        public static string Import(Release release, string chosen, string cache, CancellationToken cancel)
        {
            release.Validate(); cancel.ThrowIfCancellationRequested();
            var source = Path.GetFullPath(chosen);
            if (!File.Exists(source)) throw new FileNotFoundException("The chosen package was not found.", source);
            if (!Matches(source, release)) throw new InvalidDataException("The chosen ZIP does not match the selected version.");
            Directory.CreateDirectory(cache); Paths.NoLinks(cache);
            var final = Paths.Inside(cache, release.sha256.ToLowerInvariant() + ".zip");
            var partial = final + ".partial"; Paths.NoLinks(final); Paths.NoLinks(partial);
            if (String.Equals(source, Path.GetFullPath(final), StringComparison.OrdinalIgnoreCase)) return final;
            try
            {
                using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = new byte[81920]; int count; long done = 0;
                    while ((count = input.Read(bytes, 0, bytes.Length)) > 0)
                    {
                        cancel.ThrowIfCancellationRequested();
                        if ((done += count) > release.size) throw new InvalidDataException("The chosen ZIP changed while it was copied.");
                        output.Write(bytes, 0, count);
                    }
                    output.Flush(true);
                }
                if (!Matches(partial, release)) throw new InvalidDataException("The chosen ZIP changed while it was copied.");
                if (File.Exists(final)) File.Delete(final);
                File.Move(partial, final); return final;
            }
            finally { if (File.Exists(partial)) File.Delete(partial); }
        }
        public static string Hash(string path)
        {
            using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
        public static void ValidateSha256(string value)
        {
            if (value == null || value.Length != 64) throw new InvalidDataException("A SHA-256 checksum is required.");
            foreach (char c in value) if (!Uri.IsHexDigit(c)) throw new InvalidDataException("Invalid SHA-256 checksum.");
        }
    }
}
