#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Yandex.Pay
{
    internal sealed class YandexPayAndroidBuild : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        private const string Settings = "settings.gradle";
        private const string Launcher = "launcher/build.gradle";
        private const string Start = "// Yandex Pay begin";
        private const string End = "// Yandex Pay end";
        private const string LegacyRepository = @"(?m)^apply from: [^\r\n]*// Yandex Pay bundled Maven\r?\n?";
        private const string Repository = @"def addYandexPay = { repos ->
    repos.maven {
        url = uri('https://mobile.s3.yandex.net/')
        content {
            includeGroup 'com.yandex.fintechsdk'
            includeGroup 'com.yandex.pay'
        }
    }
}
def payResolution = dependencyResolutionManagement
addYandexPay(payResolution.repositories)
gradle.beforeProject { project ->
    if (payResolution.repositoriesMode.get() == RepositoriesMode.PREFER_PROJECT) {
        def added = false
        project.repositories.all {
            if (!added) {
                added = true
                addYandexPay(project.repositories)
            }
        }
    }
}";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android) YandexPaySettings.ForBuild();
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var root = Path.GetFullPath(Path.Combine(path, ".."));
            var settings = YandexPaySettings.ForBuild();
            SetBlock(Path.Combine(root, Settings), Repository);
            SetBlock(Path.Combine(root, Launcher), $@"android.defaultConfig.manifestPlaceholders += [
    YANDEX_CLIENT_ID: '{settings.ClientId}',
    YANDEX_PAY_CLIENT_ID: '{settings.PayClientId}',
    YANDEX_OAUTH_HOST: 'oauth.yandex.ru'
]");
        }

        private static void SetBlock(string path, string block)
        {
            var original = File.ReadAllText(path);
            var contents = Regex.Replace(original, LegacyRepository, "");
            contents = Regex.Replace(contents, $@"(?ms)^{Start}\r?\n.*?^{End}\r?\n?", "");
            contents = contents.TrimEnd() + $"\n{Start}\n{block}\n{End}\n";
            if (contents != original) File.WriteAllText(path, contents);
        }
    }
}
#endif
