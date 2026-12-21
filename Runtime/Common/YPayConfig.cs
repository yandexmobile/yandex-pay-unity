namespace Yandex.Pay
{
    public enum YPayEnvironment { Production, Sandbox }
    public enum YPayLocale { System, Ru, En }
    public enum YPayTheme { System, Light, Dark }

    public sealed class YPayConfig
    {
        public YPayEnvironment Environment { get; }
        public YPayLocale Locale { get; }
        public YPayTheme Theme { get; }

        public YPayConfig(YPayEnvironment environment, YPayLocale locale = YPayLocale.System,
            YPayTheme theme = YPayTheme.System)
        {
            Environment = environment;
            Locale = locale;
            Theme = theme;
        }
    }
}
