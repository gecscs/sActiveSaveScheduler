using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Colossal.Json;
using Colossal;
using Game.SceneFlow;

namespace ActiveSaveScheduler.Localization
{
    /// <summary>
    /// Loads the mod's one-file-per-language dictionaries from embedded JSON
    /// resources and registers them with the game's localization manager.
    /// </summary>
    internal static class LocaleJsonLoader
    {
        private static readonly string[] s_Locales =
        {
            "en-US",
            "fr-FR",
            "de-DE",
            "it-IT",
            "es-ES",
            "pt-BR",
            "pl-PL",
            "ru-RU",
            "ja-JP",
            "ko-KR",
            "zh-HANS",
            "zh-HANT",
        };

        public static void RegisterAll(Setting setting)
        {
            Assembly assembly = typeof(LocaleJsonLoader).Assembly;

            foreach (string locale in s_Locales)
            {
                string resourceName = $"ActiveSaveScheduler.l10n.{locale}.json";
                using Stream stream = assembly.GetManifestResourceStream(resourceName);

                if (stream == null)
                    throw new FileNotFoundException(
                        $"Localization resource '{resourceName}' was not embedded in the mod assembly.");

                using var reader = new StreamReader(stream);
                Dictionary<string, string> translations =
                    JSON.Load(reader.ReadToEnd()).Make<Dictionary<string, string>>();

                if (translations == null)
                    throw new InvalidDataException(
                        $"Localization resource '{resourceName}' did not contain a valid string dictionary.");

                IDictionarySource source = locale == "en-US"
                    ? new LocaleEN(setting, translations)
                    : new JsonLocaleSource(setting, translations);

                GameManager.instance.localizationManager.AddSource(locale, source);
            }
        }
    }
}
