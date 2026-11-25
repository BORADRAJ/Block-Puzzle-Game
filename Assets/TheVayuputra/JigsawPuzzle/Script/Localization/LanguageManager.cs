using System;
using System.Collections.Generic;
using UnityEngine;

namespace JigsawPuzzleGame
{
    /// <summary>
    /// Single source of truth for the selected UI language. The selection is persisted and every
    /// listener is notified when it changes. The table covers Settings, the language picker and the
    /// Rank / Team screens. Korean, Chinese, Japanese and Russian glyphs come from <see cref="FontFallbacks"/>;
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

        // Grid order of the Select Language popup (two columns, row by row).
        public static readonly Language[] All =
        {
            new Language("en", "English"),
            new Language("ko", "한국어"),
            new Language("fr", "Français"),
            new Language("es", "Español"),
            new Language("de", "Deutsch"),
            new Language("pt", "Português"),
            new Language("zh", "中文"),
            new Language("ja", "日本語"),
            new Language("it", "Italiano"),
            new Language("ru", "Русский"),
        };

        private const string PrefKey = "BP_Language";

        // Column order matches All: en, ko, fr, es, de, pt, zh, ja, it, ru.
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "settings",        new[] { "Settings", "설정", "Paramètres", "Ajustes", "Einstellungen", "Configurações", "设置", "設定", "Impostazioni", "Настройки" } },
            { "language",        new[] { "Language", "언어", "Langue", "Idioma", "Sprache", "Idioma", "语言", "言語", "Lingua", "Язык" } },
            { "sound",           new[] { "Sound", "효과음", "Son", "Sonido", "Ton", "Som", "音效", "効果音", "Suoni", "Звук" } },
            { "music",           new[] { "Music", "음악", "Musique", "Música", "Musik", "Música", "音乐", "音楽", "Musica", "Музыка" } },
            { "more_apps",       new[] { "More Apps", "더 많은 앱", "Plus d'apps", "Más apps", "Mehr Apps", "Mais apps", "更多应用", "その他のアプリ", "Altre app", "Другие игры" } },
            { "social",          new[] { "Social", "소셜", "Social", "Social", "Social", "Social", "社交", "ソーシャル", "Social", "Соцсети" } },
            { "select_language", new[] { "Select Language", "언어 선택", "Choisir la langue", "Elegir idioma", "Sprache wählen", "Escolher idioma", "选择语言", "言語を選択", "Scegli lingua", "Выбор языка" } },
            { "select",          new[] { "Select", "선택", "Valider", "Seleccionar", "Auswählen", "Selecionar", "选择", "選択", "Seleziona", "Выбрать" } },
            { "coming_soon",     new[] { "Coming soon!", "곧 출시!", "Bientôt disponible !", "¡Próximamente!", "Demnächst verfügbar!", "Em breve!", "敬请期待！", "近日公開！", "Prossimamente!", "Скоро!" } },
            { "version",         new[] { "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver.", "Ver." } },
            { "languages",       new[] { "Languages", "언어", "Langues", "Idiomas", "Sprachen", "Idiomas", "语言", "言語", "Lingue", "Языки" } },
            { "rate_us",         new[] { "Rate Us", "평가하기", "Notez-nous", "Califícanos", "Bewerten", "Avalie-nos", "给我们评分", "評価する", "Valutaci", "Оценить" } },
            { "invite_friends",  new[] { "Invite Friends", "친구 초대", "Inviter des amis", "Invitar amigos", "Freunde einladen", "Convidar amigos", "邀请好友", "友達を招待", "Invita amici", "Пригласить друзей" } },
            { "save_progress",   new[] { "Save Progress", "진행 저장", "Sauvegarder", "Guardar progreso", "Fortschritt sichern", "Salvar progresso", "保存进度", "進行状況を保存", "Salva progressi", "Сохранить прогресс" } },
            { "sync_data",       new[] { "Sync Data", "데이터 동기화", "Synchroniser", "Sincronizar", "Daten synchronisieren", "Sincronizar", "同步数据", "データ同期", "Sincronizza", "Синхронизация" } },
            { "live_support",    new[] { "Live Support", "고객 지원", "Assistance", "Soporte", "Support", "Suporte", "在线客服", "サポート", "Assistenza", "Поддержка" } },
            { "delete_data",     new[] { "Delete Data", "데이터 삭제", "Supprimer les données", "Borrar datos", "Daten löschen", "Apagar dados", "删除数据", "データ削除", "Elimina dati", "Удалить данные" } },
            { "privacy_policy",  new[] { "Privacy Policy", "개인정보 처리방침", "Confidentialité", "Privacidad", "Datenschutz", "Privacidade", "隐私政策", "プライバシーポリシー", "Privacy", "Конфиденциальность" } },
            { "terms_of_service",new[] { "Terms of Services", "이용약관", "Conditions", "Términos", "Nutzungsbedingungen", "Termos de uso", "服务条款", "利用規約", "Termini", "Условия" } },
            { "on",              new[] { "On", "켜짐", "Oui", "Sí", "An", "Sim", "开", "オン", "Sì", "Вкл" } },
            { "off",             new[] { "Off", "꺼짐", "Non", "No", "Aus", "Não", "关", "オフ", "No", "Выкл" } },
            { "rank",            new[] { "Rank", "순위", "Classement", "Ranking", "Rangliste", "Ranking", "排行", "ランキング", "Classifica", "Рейтинг" } },
            { "shop",            new[] { "Shop", "상점", "Boutique", "Tienda", "Shop", "Loja", "商店", "ショップ", "Negozio", "Магазин" } },
            { "home",            new[] { "Home", "홈", "Accueil", "Inicio", "Start", "Início", "主页", "ホーム", "Home", "Главная" } },
            { "events",          new[] { "Events", "이벤트", "Événements", "Eventos", "Events", "Eventos", "活动", "イベント", "Eventi", "События" } },
            { "team",            new[] { "Team", "팀", "Équipe", "Equipo", "Team", "Equipe", "团队", "チーム", "Squadra", "Команда" } },
            { "soon_title",      new[] { "Coming Soon", "출시 예정", "Bientôt", "Próximamente", "Demnächst", "Em breve", "即将推出", "近日公開", "Prossimamente", "Скоро" } },
            { "rank_sub",        new[] { "Compete with players around the world!", "전 세계 플레이어와 경쟁하세요!", "Affrontez des joueurs du monde entier !", "¡Compite con jugadores de todo el mundo!", "Tritt gegen Spieler aus aller Welt an!", "Dispute com jogadores do mundo todo!", "与全世界的玩家一较高下！", "世界中のプレイヤーと競い合おう！", "Sfida giocatori di tutto il mondo!", "Соревнуйтесь с игроками со всего мира!" } },
            { "rank_card",       new[] { "Leaderboards are on the way", "리더보드가 곧 찾아옵니다", "Les classements arrivent bientôt", "Las clasificaciones están en camino", "Ranglisten sind unterwegs", "Os rankings estão a caminho", "排行榜即将上线", "ランキングは近日登場", "Le classifiche stanno arrivando", "Таблицы лидеров уже в пути" } },
            { "team_sub",        new[] { "Build your team and play together!", "팀을 만들어 함께 플레이하세요!", "Formez votre équipe et jouez ensemble !", "¡Forma tu equipo y jugad juntos!", "Gründe dein Team und spielt zusammen!", "Monte sua equipe e jogue junto!", "组建团队，一起游戏！", "チームを作って一緒に遊ぼう！", "Crea la tua squadra e giocate insieme!", "Соберите команду и играйте вместе!" } },
            { "team_card",       new[] { "Team challenges are on the way", "팀 챌린지가 곧 찾아옵니다", "Les défis d'équipe arrivent bientôt", "Los desafíos en equipo están en camino", "Team-Herausforderungen sind unterwegs", "Os desafios em equipe estão a caminho", "团队挑战即将上线", "チームチャレンジは近日登場", "Le sfide a squadre stanno arrivando", "Командные испытания уже в пути" } },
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
