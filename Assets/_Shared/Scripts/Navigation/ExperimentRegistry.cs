using System.Collections.Generic;

namespace Adilisha.Shared.Navigation
{
    /// <summary>
    /// Single source of truth mapping experiment slug -> hosting URL.
    /// Update this file when you add a new experiment. Lab stations and
    /// tooling should read from here rather than hard-coding URLs.
    /// </summary>
    public static class ExperimentRegistry
    {
        public const string LabSlug = "lab";

        // Development URLs (one static server per experiment, on its own port).
        // Kept next to production so the mapping is obvious in one place.
        private static readonly Dictionary<string, string> s_devUrls = new()
        {
            { "lab",           "http://localhost:8090/" },
            { "build-circuit", "http://localhost:8091/" },
            { "chemical-kinetics", "http://localhost:8092/" },
        };

        private const string ProdBaseUrl = "https://lab.adilishastemlabs.com/sims/";

        public static string GetDevUrl(string slug)
        {
            return slug != null && s_devUrls.TryGetValue(slug, out var url) ? url : null;
        }

        public static string GetProdUrl(string slug)
        {
            return string.IsNullOrEmpty(slug) ? null : ProdBaseUrl + slug + "/";
        }

        /// <summary>
        /// kebab-case path segment (e.g. <c>build-circuit</c>). Rejects empty
        /// strings, path traversal, and anything that is not a single URL segment.
        /// </summary>
        public static bool IsValidSlug(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return false;

            var lastWasHyphen = true; // leading hyphen is invalid
            for (var i = 0; i < slug.Length; i++)
            {
                var c = slug[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    lastWasHyphen = false;
                    continue;
                }

                if (c == '-' && !lastWasHyphen)
                {
                    lastWasHyphen = true;
                    continue;
                }

                return false;
            }

            return !lastWasHyphen;
        }

        public static IEnumerable<string> AllSlugs => s_devUrls.Keys;
    }
}
