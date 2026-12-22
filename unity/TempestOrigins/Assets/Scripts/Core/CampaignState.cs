using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    /// <summary>
    /// Tracks active Campaign chapter progression (Prologue -> c1..c7 -> Epilogue)
    /// driven by boss victories and story pact milestones.
    /// </summary>
    public static class CampaignState
    {
        public static readonly IReadOnlyList<string> MajorBosses = new[]
        {
            "black_serpent", "direwolf_leader", "ifrit", "orc_disaster"
        };

        public static string ResolveCurrentChapterId(bool veldoraPact, bool ifritDefeated, bool orcDefeated, int killsCount)
        {
            if (orcDefeated) return "epilogue";
            if (ifritDefeated) return "c7";
            if (veldoraPact && killsCount >= 3) return "c4";
            if (veldoraPact) return "c2";
            return "c1";
        }

        public static bool IsCampaignComplete(bool veldoraPact, bool ifritDefeated, bool orcDefeated)
        {
            return veldoraPact && ifritDefeated && orcDefeated;
        }
    }
}
