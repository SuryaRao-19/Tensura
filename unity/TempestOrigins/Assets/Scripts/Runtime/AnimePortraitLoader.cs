using System.Collections.Generic;
using TempestOrigins.Core;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Cached loader for painted 512x512 anime bust portraits in Assets/Resources/AnimePortraits/.
    /// </summary>
    public static class AnimePortraitLoader
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Load(string speakerOrKey, int studyId = -1)
        {
            var info = AnimePortraitCatalog.ResolveInfo(speakerOrKey, studyId);
            if (info == null)
                return null;

            if (Cache.TryGetValue(info.Key, out var cached) && cached != null)
                return cached;

            var tex = Resources.Load<Texture2D>(info.ResourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                Cache[info.Key] = tex;
            }
            return tex;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
