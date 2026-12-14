using System.Collections.Generic;
using Colossal;

namespace ActiveSaveScheduler.Localization
{
    /// <summary>
    /// English localization source.
    /// English strings are maintained in l10n/en-US.json; this class keeps
    /// the conventional LocaleEN entry point used by the mod's localization
    /// registration while sharing the JSON-backed localization adapter.
    /// </summary>
    internal sealed class LocaleEN : IDictionarySource
    {
        private readonly JsonLocaleSource m_Source;

        public LocaleEN(Setting setting, Dictionary<string, string> translations)
        {
            m_Source = new JsonLocaleSource(setting, translations);
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            return m_Source.ReadEntries(errors, indexCounts);
        }

        public void Unload()
        {
            m_Source.Unload();
        }
    }
}
