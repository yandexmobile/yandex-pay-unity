using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Yandex.Pay
{
    [Serializable]
    internal sealed class YandexPaySettings
    {
        private const string SettingsPath = "Project/Yandex Pay";
        private const string FilePath = "ProjectSettings/YandexPay.json";
        private const string ClientLabel = "Client ID";
        private const string PayClientLabel = "Pay Client ID";
        private const string InvalidId = "Enter a valid {0} in Project Settings > Yandex Pay.";
        private const string IdPattern = @"\A[A-Za-z0-9_-]+\z";

        public string ClientId = "";
        public string PayClientId = "";

        [SettingsProvider]
        private static SettingsProvider CreateProvider()
        {
            YandexPaySettings settings = null;
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                activateHandler = (_, __) => settings = Load(),
                guiHandler = _ => settings.Draw()
            };
        }

        private void Draw()
        {
            EditorGUI.BeginChangeCheck();
            ClientId = EditorGUILayout.TextField(ClientLabel, ClientId);
            PayClientId = EditorGUILayout.TextField(PayClientLabel, PayClientId);
            if (EditorGUI.EndChangeCheck())
                File.WriteAllText(FilePath, JsonUtility.ToJson(this, true) + "\n");
            if (ValidationError() is string error)
                EditorGUILayout.HelpBox(error, MessageType.Warning);
        }

        private static YandexPaySettings Load() => File.Exists(FilePath)
            ? JsonUtility.FromJson<YandexPaySettings>(File.ReadAllText(FilePath)) ?? new YandexPaySettings()
            : new YandexPaySettings();

        private string ValidationError()
        {
            if (!Regex.IsMatch(ClientId ?? "", IdPattern)) return string.Format(InvalidId, ClientLabel);
            if (!Regex.IsMatch(PayClientId ?? "", IdPattern)) return string.Format(InvalidId, PayClientLabel);
            return null;
        }

        internal static YandexPaySettings ForBuild()
        {
            var settings = Load();
            if (settings.ValidationError() is string error) throw new BuildFailedException(error);
            return settings;
        }
    }
}
