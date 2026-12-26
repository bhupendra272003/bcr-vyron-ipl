using System.Collections.Generic;

namespace IPLLegends.Presentation
{
    /// <summary>Canonical scene names for the offline front-end flow.</summary>
    public static class FrontEndSceneCatalog
    {
        public const string MainMenu = "IPLLegends_MainMenu";
        public const string FranchiseHub = "IPLLegends_FranchiseHub";
        public const string TeamSelection = "IPLLegends_TeamSelection";
        public const string MatchSetup = "IPLLegends_MatchSetup";
        public const string MatchBlockout = "IPLLegends_Match_Blockout";

        private static readonly string[] frontEnd =
        {
            MainMenu, FranchiseHub, TeamSelection, MatchSetup
        };

        public static IReadOnlyList<string> FrontEndScenes => frontEnd;
        /// <summary>Continue opens a saved local career, or the hub when none exist.</summary>
        public static string GetContinueCareerTarget(bool hasSavedCareer)
        {
            return hasSavedCareer ? TeamSelection : FranchiseHub;
        }

        public static bool IsFrontEndScene(string sceneName)
        {
            for (int i = 0; i < frontEnd.Length; i++)
                if (frontEnd[i] == sceneName) return true;
            return false;
        }
    }
}
