namespace JigsawPuzzleGame.AppUI
{
    /// <summary>
    /// External links opened from the Settings popup. Fill these in before release;
    /// an empty value shows a "Coming soon" toast instead of opening anything.
    /// </summary>
    public static class SettingsLinks
    {
        // Example: "https://play.google.com/store/apps/dev?id=YOUR_DEVELOPER_ID"
        public const string MoreAppsUrl = "";

        // Example: "https://www.facebook.com/yourpage" or your Instagram / YouTube page.
        public const string SocialUrl = "";

        // Store page for "Rate Us", e.g. "market://details?id=" + your package name.
        public const string RateUsUrl = "";

        // Community invite shown in the Support popup (from the design; never expires).
        public const string DiscordUrl = "https://discord.gg/DRPNRtnCvj";

        // Hosted legal pages: one document covers both, so Privacy Policy and Terms of Service open the same link.
        public const string LegalUrl = "https://docs.google.com/document/d/1ZDm8El6GCDvgiRtNhJGRVGwx5HIyLxDyp7bZDyYHcAI/edit?tab=t.0";
        public const string PrivacyUrl = LegalUrl;
        public const string TermsUrl = LegalUrl;
    }
}
