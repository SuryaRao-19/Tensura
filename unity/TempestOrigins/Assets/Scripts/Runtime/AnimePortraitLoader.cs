using TempestOrigins.Core;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    public static class AnimePortraitLoader
    {
        // Let Unity reuse loaded resources without pinning every visited expression
        // in a static dictionary across scene transitions.
        public static Texture2D Load(string speakerOrKey, int studyId = -1)
        {
            var info = AnimePortraitCatalog.ResolveInfo(speakerOrKey, studyId);
            return LoadExpression(info?.Key, "neutral", out _);
        }

        public static Texture2D LoadExpression(string key, string expression, out string badge) =>
            AnimePortraitCatalog.LoadExpression<Texture2D>(key, expression, Resources.Load<Texture2D>, out badge);
    }
}
