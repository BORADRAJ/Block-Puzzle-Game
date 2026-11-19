using System;
using System.Collections.Generic;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Single source of truth for the selected UI language. The selection is persisted and every
    /// listener is notified when it changes. Currently the string table covers the Settings popup;
    /// add keys to <see cref="Table"/> to localize more screens.
    /// </summary>
    public static class LanguageManager
    {
        public readonly struct Language
        {
            public readonly string Code;
            public readonly string NativeName;

            public Language(string code, string nativeName)
            {
                Code = code;
                NativeName = nativeName;
            }
        }

        public static readonly Language[] All =
        {
            new Language("en", "English"),
            new Language("es", "Español"),
            new Language("fr", "Français"),
            new Language("de", "Deutsch"),
            new Language("pt", "Português"),
            new Language("id", "Bahasa Indonesia"),
        };

        private const string PrefKey = "BP_Language";

        // Column order matches All: en, es, fr, de, pt, id.
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "settings",        new[] { "Settings", "Ajustes", "Paramètres", "Einstellungen", "Configurações", "Pengaturan" } },
            { "language",        new[] { "Language", "Idioma", "Langue", "Sprache", "Idioma", "Bahasa" } },
            { "sound",           new[] { "Sound", "Sonido", "Son", "Ton", "Som", "Suara" } },
            { "music",           new[] { "Music", "Música", "Musique", "Musik", "Música", "Musik" } },
            { "more_apps",       new[] { "More Apps", "Más apps", "Plus d'apps", "Mehr Apps", "Mais apps", "Aplikasi Lain" } },
            { "social",          new[] { "Social", "Social", "Social", "Social", "Social", "Sosial" } },
            { "select_language", new[] { "Select Language", "Elegir idioma", "Choisir la langue", "Sprache wählen", "Escolher idioma", "Pilih Bahasa" } },
            { "coming_soon",     new[] { "Coming soon!", "¡Próximamente!", "Bientôt disponible !", "Demnächst verfügbar!", "Em breve!", "Segera hadir!" } },
            { "version",         new[] { "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver." } },
            { "languages",       new[] { "Languages", "Idiomas", "Langues", "Sprachen", "Idiomas", "Bahasa" } },
            { "rate_us",         new[] { "Rate Us", "Califícanos", "Notez-nous", "Bewerten", "Avalie-nos", "Beri Nilai" } },
            { "invite_friends",  new[] { "Invite Friends", "Invitar amigos", "Inviter des amis", "Freunde einladen", "Convidar amigos", "Undang Teman" } },
            { "save_progress",   new[] { "Save Progress", "Guardar progreso", "Sauvegarder", "Fortschritt sichern", "Salvar progresso", "Simpan Progres" } },
            { "sync_data",       new[] { "Sync Data", "Sincronizar", "Synchroniser", "Daten synchronisieren", "Sincronizar", "Sinkron Data" } },
            { "live_support",    new[] { "Live Support", "Soporte", "Assistance", "Support", "Suporte", "Bantuan" } },
            { "delete_data",     new[] { "Delete Data", "Borrar datos", "Supprimer les données", "Daten löschen", "Apagar dados", "Hapus Data" } },
            { "privacy_policy",  new[] { "Privacy Policy", "Privacidad", "Confidentialité", "Datenschutz", "Privacidade", "Kebijakan Privasi" } },
            { "terms_of_service",new[] { "Terms of Services", "Términos", "Conditions", "Nutzungsbedingungen", "Termos de uso", "Ketentuan Layanan" } },
            { "on",              new[] { "On", "Sí", "Oui", "An", "Sim", "Aktif" } },
            { "off",             new[] { "Off", "No", "Non", "Aus", "Não", "Mati" } },
        };

        private static int index = -1;

        public static event Action Changed;

        public static int Index
        {
            get
            {
                if (index < 0)
                    index = Resolve(PlayerPrefs.GetString(PrefKey, "en"));
                return index;
            }
        }

        public static Language Current => All[Index];

        public static void Set(int newIndex)
        {
            newIndex = Mathf.Clamp(newIndex, 0, All.Length - 1);
            if (newIndex == Index)
                return;

            index = newIndex;
            PlayerPrefs.SetString(PrefKey, All[newIndex].Code);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string T(string key)
        {
            if (Table.TryGetValue(key, out string[] values))
                return values[Index];
            return key;
        }

        private static int Resolve(string code)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Code == code)
                    return i;
            return 0;
        }
    }
}
