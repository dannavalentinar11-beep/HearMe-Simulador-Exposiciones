namespace HearMe.UI
{
    /// <summary>
    /// Íconos de Material Icons Round (Google, licencia Apache 2.0). La fuente de íconos está como respaldo de la
    /// fuente de texto, así que un ícono se escribe dentro de cualquier texto con <see cref="Label"/>.
    /// </summary>
    public static class HearMeIcons
    {
        public const string Mic = "";
        public const string MicOff = "";
        public const string Play = "";
        public const string Pause = "";
        public const string Stop = "";
        public const string History = "";
        public const string Settings = "";
        public const string Back = "";
        public const string Forward = "";
        public const string Insights = "";
        public const string Delete = "";
        public const string Document = "";
        public const string Folder = "";
        public const string Refresh = "";
        public const string Sparkle = "";
        public const string Check = "";
        public const string Timer = "";
        public const string Logout = "";
        public const string Help = "";
        public const string Waveform = "";
        public const string Speaker = "";
        public const string Eye = "";
        public const string Groups = "";
        public const string Lightbulb = "";
        public const string Download = "";
        public const string Flag = "";
        public const string Trophy = "";
        public const string Quote = "";
        public const string Warning = "";
        public const string TaskDone = "";
        public const string Trend = "";
        public const string Rocket = "";
        public const string Headphones = "";
        public const string Event = "";
        public const string EditNote = "";
        public const string Close = "";
        public const string Info = "";
        public const string Presenter = "";

        /// <summary>Ícono + texto alineados (el ícono un poco más grande y centrado en la línea).</summary>
        public static string Label(string icon, string text)
        {
            return string.IsNullOrEmpty(icon) ? text : $"<font=\"HearMeIcons\"><size=120%><voffset=-0.18em>{icon}</voffset></size></font>  {text}";
        }
    }
}
