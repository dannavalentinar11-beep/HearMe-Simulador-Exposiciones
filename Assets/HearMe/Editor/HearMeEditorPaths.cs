namespace HearMe.EditorTools
{
    /// <summary>Rutas del proyecto usadas por las herramientas de Editor.</summary>
    internal static class HearMeEditorPaths
    {
        public const string Root = "Assets/HearMe";
        public const string Scenes = Root + "/Scenes";
        public const string Textures = Root + "/Art/Textures";

        public const string MainMenuScene = Scenes + "/MainMenu.unity";
        public const string PracticeSetupScene = Scenes + "/PracticeSetup.unity";
        public const string AuditoriumScene = Scenes + "/Auditorium.unity";
        public const string ResultsScene = Scenes + "/Results.unity";

        public const string Materials = Root + "/Art/Materials";
        public const string VolumeProfile = "Assets/Settings/SampleSceneProfile.asset";

        public const string RoundedSprite = Textures + "/HM_Rounded.png";
        public const string GlowSprite = Textures + "/HM_Glow.png";
        public const string BackgroundSprite = Textures + "/HM_BackgroundGradient.png";

        public const string TmpSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static readonly string[] Folders =
        {
            Root + "/Scenes",
            Root + "/Scripts/Core",
            Root + "/Scripts/UI",
            Root + "/Scripts/Practice",
            Root + "/Scripts/Results",
            Root + "/Art/Models",
            Root + "/Art/Materials",
            Root + "/Art/Textures",
            Root + "/Prefabs",
            Root + "/Audio",
            Root + "/Documentation",
        };
    }
}
