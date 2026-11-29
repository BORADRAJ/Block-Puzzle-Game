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
            { "rate_question",   new[] { "Are you enjoying the game?", "게임이 즐거우신가요?", "Vous aimez le jeu ?", "¿Te gusta el juego?", "Gefällt dir das Spiel?", "Está gostando do jogo?", "你喜欢这个游戏吗？", "ゲームを楽しんでいますか？", "Ti piace il gioco?", "Вам нравится игра?" } },
            { "rate_feedback",   new[] { "Your feedback helps us shine!", "여러분의 의견이 큰 힘이 됩니다!", "Votre avis nous aide à briller !", "¡Tu opinión nos ayuda a brillar!", "Dein Feedback lässt uns strahlen!", "Sua opinião nos ajuda a brilhar!", "你的反馈让我们更出色！", "あなたの声が励みになります！", "Il tuo parere ci aiuta a brillare!", "Ваш отзыв помогает нам расти!" } },
            { "rate_low",        new[] { "1–3 Stars", "별 1–3개", "1–3 étoiles", "1–3 estrellas", "1–3 Sterne", "1–3 estrelas", "1–3 星", "星 1–3", "1–3 stelle", "1–3 звезды" } },
            { "rate_high",       new[] { "4–5 Stars", "별 4–5개", "4–5 étoiles", "4–5 estrellas", "4–5 Sterne", "4–5 estrelas", "4–5 星", "星 4–5", "4–5 stelle", "4–5 звёзд" } },
            { "support_title",   new[] { "Support", "지원", "Assistance", "Soporte", "Support", "Suporte", "支持", "サポート", "Assistenza", "Поддержка" } },
            { "support_join_text", new[] { "Join our community\nand share your ideas!", "커뮤니티에 참여해 아이디어를 공유하세요!", "Rejoignez notre communauté et partagez vos idées !", "¡Únete a nuestra comunidad y comparte tus ideas!", "Tritt unserer Community bei und teile deine Ideen!", "Junte-se à nossa comunidade e compartilhe suas ideias!", "加入我们的社区，分享你的想法！", "コミュニティに参加してアイデアを共有しよう！", "Unisciti alla nostra community e condividi le tue idee!", "Присоединяйтесь к сообществу и делитесь идеями!" } },
            { "notifications",   new[] { "Notifications", "알림", "Notifications", "Notificaciones", "Benachrichtigungen", "Notificações", "通知", "通知", "Notifiche", "Уведомления" } },
            { "blocked",         new[] { "Blocked", "차단됨", "Bloquées", "Bloqueadas", "Blockiert", "Bloqueadas", "已屏蔽", "ブロック中", "Bloccate", "Заблокированы" } },
            { "notifications_on", new[] { "Daily reminders are on", "매일 알림이 켜졌어요", "Rappels quotidiens activés", "Recordatorios diarios activados", "Tägliche Erinnerungen an", "Lembretes diários ativados", "每日提醒已开启", "毎日のお知らせをオンにしました", "Promemoria giornalieri attivi", "Ежедневные напоминания включены" } },
            { "notifications_off", new[] { "Daily reminders are off", "매일 알림이 꺼졌어요", "Rappels quotidiens désactivés", "Recordatorios diarios desactivados", "Tägliche Erinnerungen aus", "Lembretes diários desativados", "每日提醒已关闭", "毎日のお知らせをオフにしました", "Promemoria giornalieri disattivati", "Ежедневные напоминания выключены" } },
            { "notifications_blocked", new[] { "Allow notifications in your phone settings", "휴대폰 설정에서 알림을 허용해 주세요", "Autorisez les notifications dans les réglages du téléphone", "Permite las notificaciones en los ajustes del teléfono", "Erlaube Benachrichtigungen in den Handy-Einstellungen", "Permita as notificações nas configurações do celular", "请在手机设置中允许通知", "端末の設定で通知を許可してください", "Consenti le notifiche nelle impostazioni del telefono", "Разрешите уведомления в настройках телефона" } },
            { "notifications_channel", new[] { "Daily Reminders", "매일 알림", "Rappels quotidiens", "Recordatorios diarios", "Tägliche Erinnerungen", "Lembretes diários", "每日提醒", "毎日のお知らせ", "Promemoria giornalieri", "Ежедневные напоминания" } },
            { "notifications_channel_info", new[] { "Puzzle reminders at 10:00, 12:00 and 19:00", "10:00, 12:00, 19:00 퍼즐 알림", "Rappels puzzle à 10 h, 12 h et 19 h", "Recordatorios a las 10:00, 12:00 y 19:00", "Puzzle-Erinnerungen um 10, 12 und 19 Uhr", "Lembretes às 10:00, 12:00 e 19:00", "10:00、12:00、19:00 的拼图提醒", "10時・12時・19時のパズルのお知らせ", "Promemoria alle 10:00, 12:00 e 19:00", "Напоминания в 10:00, 12:00 и 19:00" } },
            { "ad_loading",      new[] { "Loading Advertisement", "광고 불러오는 중", "Chargement de la publicité", "Cargando anuncio", "Werbung wird geladen", "Carregando anúncio", "正在加载广告", "広告を読み込み中", "Caricamento pubblicità", "Загрузка рекламы" } },
            { "ad_preparing",    new[] { "Preparing Your Experience...", "게임을 준비하고 있어요...", "Préparation de votre expérience...", "Preparando tu experiencia...", "Dein Spiel wird vorbereitet...", "Preparando sua experiência...", "正在为你准备...", "準備しています...", "Prepariamo la tua esperienza...", "Готовим игру для вас..." } },
            { "iap_success",     new[] { "Purchase successful!", "구매 완료!", "Achat réussi !", "¡Compra realizada!", "Kauf erfolgreich!", "Compra concluída!", "购买成功！", "購入完了！", "Acquisto completato!", "Покупка выполнена!" } },
            { "iap_cancelled",   new[] { "Purchase cancelled", "구매가 취소되었어요", "Achat annulé", "Compra cancelada", "Kauf abgebrochen", "Compra cancelada", "购买已取消", "購入をキャンセルしました", "Acquisto annullato", "Покупка отменена" } },
            { "iap_pending",     new[] { "Payment pending. Your items arrive when it completes.", "결제 대기 중이에요. 완료되면 아이템이 지급돼요.", "Paiement en attente. Vos articles arriveront une fois validé.", "Pago pendiente. Recibirás tus artículos al completarse.", "Zahlung ausstehend. Du erhältst alles, sobald sie abgeschlossen ist.", "Pagamento pendente. Seus itens chegam quando ele for concluído.", "付款处理中，完成后即可收到物品。", "支払い処理中です。完了すると届きます。", "Pagamento in sospeso. Riceverai gli oggetti a pagamento completato.", "Платёж обрабатывается. Покупка придёт после его завершения." } },
            { "iap_failed",      new[] { "Purchase failed. Please try again.", "구매에 실패했어요. 다시 시도해 주세요.", "L'achat a échoué. Veuillez réessayer.", "La compra falló. Inténtalo de nuevo.", "Kauf fehlgeschlagen. Bitte versuche es erneut.", "A compra falhou. Tente novamente.", "购买失败，请重试。", "購入に失敗しました。もう一度お試しください。", "Acquisto non riuscito. Riprova.", "Не удалось купить. Попробуйте ещё раз." } },
            { "iap_unavailable", new[] { "Store not available. Check your connection and Google Play.", "스토어를 사용할 수 없어요. 연결과 Google Play를 확인해 주세요.", "Boutique indisponible. Vérifiez la connexion et Google Play.", "Tienda no disponible. Revisa la conexión y Google Play.", "Shop nicht verfügbar. Prüfe Verbindung und Google Play.", "Loja indisponível. Verifique a conexão e o Google Play.", "商店不可用，请检查网络和 Google Play。", "ストアを利用できません。接続と Google Play をご確認ください。", "Negozio non disponibile. Controlla la connessione e Google Play.", "Магазин недоступен. Проверьте сеть и Google Play." } },
            { "iap_owned",       new[] { "You already own this", "이미 구매한 상품이에요", "Vous possédez déjà cet article", "Ya tienes este artículo", "Das besitzt du bereits", "Você já possui este item", "你已拥有此商品", "購入済みです", "Lo possiedi già", "У вас это уже есть" } },
            { "iap_owned_label", new[] { "Owned", "보유 중", "Acquis", "Comprado", "Gekauft", "Comprado", "已拥有", "購入済み", "Acquistato", "Куплено" } },
            { "iap_busy",        new[] { "A purchase is already in progress", "이미 구매가 진행 중이에요", "Un achat est déjà en cours", "Ya hay una compra en curso", "Ein Kauf läuft bereits", "Já há uma compra em andamento", "已有购买正在进行", "購入処理中です", "C'è già un acquisto in corso", "Покупка уже выполняется" } },
            { "watch_ad_button", new[] { "Watch Ad", "광고 보기", "Voir la pub", "Ver anuncio", "Video ansehen", "Ver anúncio", "看广告", "広告を見る", "Guarda video", "Смотреть" } },
            { "hints_added",     new[] { "+{0} Hints added!", "힌트 +{0}개 획득!", "+{0} indices ajoutés !", "¡+{0} pistas añadidas!", "+{0} Hinweise erhalten!", "+{0} dicas adicionadas!", "获得 {0} 个提示！", "ヒント +{0} 個ゲット！", "+{0} suggerimenti aggiunti!", "+{0} подсказок добавлено!" } },
            { "ad_not_ready",    new[] { "No video available right now. Try again soon.", "지금은 영상이 없어요. 잠시 후 다시 시도해 주세요.", "Aucune vidéo disponible. Réessayez bientôt.", "No hay video disponible ahora. Inténtalo pronto.", "Gerade kein Video verfügbar. Versuch es gleich nochmal.", "Nenhum vídeo disponível agora. Tente em breve.", "暂时没有可播放的视频，请稍后再试。", "今は動画がありません。しばらくしてからお試しください。", "Nessun video disponibile ora. Riprova tra poco.", "Сейчас нет видео. Попробуйте чуть позже." } },
            { "ad_watch_full_hints", new[] { "Watch the whole video to get your Hints.", "영상을 끝까지 보면 힌트를 받아요.", "Regardez toute la vidéo pour obtenir vos indices.", "Mira el video completo para recibir tus pistas.", "Sieh dir das ganze Video an, um deine Hinweise zu bekommen.", "Assista ao vídeo inteiro para ganhar suas dicas.", "看完整个视频即可获得提示。", "動画を最後まで見るとヒントがもらえます。", "Guarda tutto il video per ricevere i suggerimenti.", "Досмотрите видео до конца, чтобы получить подсказки." } },
            { "hint_pack",       new[] { "Hint Pack", "힌트 팩", "Pack d'indices", "Pack de pistas", "Hinweis-Paket", "Pacote de dicas", "提示包", "ヒントパック", "Pacchetto suggerimenti", "Набор подсказок" } },
            { "hint_bundle",     new[] { "Hint Bundle", "힌트 번들", "Lot d'indices", "Lote de pistas", "Hinweis-Bündel", "Kit de dicas", "提示礼包", "ヒントバンドル", "Bundle suggerimenti", "Пакет подсказок" } },
            { "piggy_empty",     new[] { "Empty", "비어 있음", "Vide", "Vacía", "Leer", "Vazio", "空的", "からっぽ", "Vuoto", "Пусто" } },
            { "piggy_full",      new[] { "Full!", "가득 찼어요!", "Pleine !", "¡Llena!", "Voll!", "Cheio!", "满了！", "満タン！", "Pieno!", "Полна!" } },
            { "piggy_levels_to_go", new[] { "{0} levels to go", "{0}레벨 남음", "Encore {0} niveaux", "Faltan {0} niveles", "Noch {0} Level", "Faltam {0} níveis", "还差 {0} 关", "あと {0} レベル", "Ancora {0} livelli", "Ещё {0} ур." } },
            { "piggy_body_locked", new[] { "Finish {0} more puzzles to fill your piggy!", "퍼즐 {0}개를 더 완성하면 저금통이 가득 차요!", "Terminez encore {0} puzzles pour remplir votre cochon !", "¡Completa {0} puzles más para llenar tu cerdito!", "Löse noch {0} Puzzles, um dein Sparschwein zu füllen!", "Complete mais {0} quebra-cabeças para encher o porquinho!", "再完成 {0} 个拼图就能装满存钱罐！", "あと {0} 個パズルを完成させると貯金箱が満タン！", "Completa altri {0} puzzle per riempire il salvadanaio!", "Соберите ещё {0} пазлов, чтобы наполнить копилку!" } },
            { "piggy_body_full", new[] { "Your piggy is full! Break it to collect your coins!", "저금통이 가득 찼어요! 깨서 코인을 받으세요!", "Votre cochon est plein ! Cassez-le pour récupérer vos pièces !", "¡Tu cerdito está lleno! ¡Rómpelo y recoge tus monedas!", "Dein Sparschwein ist voll! Zerbrich es und hol dir die Münzen!", "Seu porquinho está cheio! Quebre-o para pegar as moedas!", "存钱罐满了！打破它领取金币！", "貯金箱が満タン！割ってコインを受け取ろう！", "Il salvadanaio è pieno! Rompilo per raccogliere le monete!", "Копилка полна! Разбейте её и заберите монеты!" } },
            { "piggy_break",     new[] { "Break the piggy", "저금통 깨기", "Casser le cochon", "Romper el cerdito", "Sparschwein knacken", "Quebrar o porquinho", "打破存钱罐", "貯金箱を割る", "Rompi il salvadanaio", "Разбить копилку" } },
            { "piggy_reward",    new[] { "+{0} coins from your piggy!", "저금통에서 +{0} 코인!", "+{0} pièces de votre cochon !", "¡+{0} monedas de tu cerdito!", "+{0} Münzen aus dem Sparschwein!", "+{0} moedas do porquinho!", "存钱罐 +{0} 金币！", "貯金箱から +{0} コイン！", "+{0} monete dal salvadanaio!", "+{0} монет из копилки!" } },
            { "join_community",  new[] { "Join Community", "커뮤니티 참여", "Rejoindre", "Unirse", "Beitreten", "Participar", "加入社区", "参加する", "Unisciti", "Вступить" } },
            { "delete_data",     new[] { "Delete Data", "데이터 삭제", "Supprimer les données", "Borrar datos", "Daten löschen", "Apagar dados", "删除数据", "データ削除", "Elimina dati", "Удалить данные" } },
            { "privacy_policy",  new[] { "Privacy Policy", "개인정보 처리방침", "Confidentialité", "Privacidad", "Datenschutz", "Privacidade", "隐私政策", "プライバシーポリシー", "Privacy", "Конфиденциальность" } },
            { "terms_of_service",new[] { "Terms of Services", "이용약관", "Conditions", "Términos", "Nutzungsbedingungen", "Termos de uso", "服务条款", "利用規約", "Termini", "Условия" } },
            { "on",              new[] { "On", "켜짐", "Oui", "Sí", "An", "Sim", "开", "オン", "Sì", "Вкл" } },
            { "off",             new[] { "Off", "꺼짐", "Non", "No", "Aus", "Não", "关", "オフ", "No", "Выкл" } },
            { "rank",            new[] { "Rank", "순위", "Classement", "Ranking", "Rangliste", "Ranking", "排行", "ランキング", "Classifica", "Рейтинг" } },
            { "shop",            new[] { "Shop", "상점", "Boutique", "Tienda", "Shop", "Loja", "商店", "ショップ", "Negozio", "Магазин" } },
            { "categories",      new[] { "Categories", "카테고리", "Catégories", "Categorías", "Kategorien", "Categorias", "分类", "カテゴリー", "Categorie", "Категории" } },
            { "cloud_saving",      new[] { "Saving Progress...", "저장 중...", "Sauvegarde...", "Guardando...", "Wird gesichert...", "Salvando...", "正在保存…", "保存中…", "Salvataggio...", "Сохранение..." } },
            { "cloud_syncing",     new[] { "Syncing...", "동기화 중...", "Synchronisation...", "Sincronizando...", "Synchronisiere...", "Sincronizando...", "正在同步…", "同期中…", "Sincronizzazione...", "Синхронизация..." } },
            { "cloud_saved",       new[] { "Progress Saved Successfully!", "진행 상황이 저장되었습니다!", "Progression sauvegardée !", "¡Progreso guardado!", "Fortschritt gesichert!", "Progresso salvo!", "进度保存成功！", "進行状況を保存しました！", "Progressi salvati!", "Прогресс сохранён!" } },
            { "cloud_synced",      new[] { "Successfully Synced!", "동기화 완료!", "Synchronisation réussie !", "¡Sincronizado!", "Erfolgreich synchronisiert!", "Sincronizado!", "同步成功！", "同期しました！", "Sincronizzato!", "Синхронизировано!" } },
            { "cloud_save_failed", new[] { "Unable to Save. Please Try Again.", "저장할 수 없습니다. 다시 시도하세요.", "Échec de la sauvegarde. Réessayez.", "No se pudo guardar. Inténtalo de nuevo.", "Sichern fehlgeschlagen. Bitte erneut versuchen.", "Não foi possível salvar. Tente novamente.", "无法保存，请重试。", "保存できません。もう一度お試しください。", "Salvataggio non riuscito. Riprova.", "Не удалось сохранить. Повторите попытку." } },
            { "cloud_sync_failed", new[] { "Sync Failed. Please Try Again.", "동기화에 실패했습니다. 다시 시도하세요.", "Échec de la synchronisation. Réessayez.", "Error al sincronizar. Inténtalo de nuevo.", "Synchronisierung fehlgeschlagen. Bitte erneut versuchen.", "Falha na sincronização. Tente novamente.", "同步失败，请重试。", "同期に失敗しました。もう一度お試しください。", "Sincronizzazione non riuscita. Riprova.", "Ошибка синхронизации. Повторите попытку." } },
            { "cloud_offline",     new[] { "No Internet Connection", "인터넷 연결 없음", "Pas de connexion Internet", "Sin conexión a Internet", "Keine Internetverbindung", "Sem conexão com a Internet", "没有网络连接", "インターネット接続がありません", "Nessuna connessione Internet", "Нет подключения к интернету" } },
            { "cloud_cancelled",   new[] { "Sign-in cancelled", "로그인이 취소되었습니다", "Connexion annulée", "Inicio de sesión cancelado", "Anmeldung abgebrochen", "Login cancelado", "已取消登录", "ログインをキャンセルしました", "Accesso annullato", "Вход отменён" } },
            { "cloud_unavailable", new[] { "Cloud save is not available here yet.", "아직 클라우드 저장을 사용할 수 없습니다.", "Sauvegarde cloud indisponible.", "El guardado en la nube aún no está disponible.", "Cloud-Speicher ist noch nicht verfügbar.", "Salvamento na nuvem ainda indisponível.", "云存档暂不可用。", "クラウド保存はまだ利用できません。", "Salvataggio cloud non ancora disponibile.", "Облачное сохранение пока недоступно." } },
            { "cloud_update",      new[] { "Please update the game to sync.", "동기화하려면 게임을 업데이트하세요.", "Mettez le jeu à jour pour synchroniser.", "Actualiza el juego para sincronizar.", "Bitte aktualisiere das Spiel.", "Atualize o jogo para sincronizar.", "请更新游戏后再同步。", "同期するにはゲームを更新してください。", "Aggiorna il gioco per sincronizzare.", "Обновите игру для синхронизации." } },
            { "account",           new[] { "Account", "계정", "Compte", "Cuenta", "Konto", "Conta", "账号", "アカウント", "Account", "Аккаунт" } },
            { "guest",             new[] { "Guest", "게스트", "Invité", "Invitado", "Gast", "Convidado", "游客", "ゲスト", "Ospite", "Гость" } },
            { "player",            new[] { "Player", "플레이어", "Joueur", "Jugador", "Spieler", "Jogador", "玩家", "プレイヤー", "Giocatore", "Игрок" } },
            { "guest_info",        new[] { "Sign in with Google to keep your progress safe.", "Google로 로그인하여 진행 상황을 보호하세요.", "Connectez-vous avec Google pour protéger votre progression.", "Inicia sesión con Google para proteger tu progreso.", "Melde dich mit Google an, um deinen Fortschritt zu sichern.", "Entre com o Google para proteger seu progresso.", "使用 Google 登录以保护您的进度。", "Google でログインして進行状況を守りましょう。", "Accedi con Google per proteggere i tuoi progressi.", "Войдите через Google, чтобы сохранить прогресс." } },
            { "sign_in_google",    new[] { "Sign in with Google", "Google로 로그인", "Se connecter avec Google", "Iniciar sesión con Google", "Mit Google anmelden", "Entrar com o Google", "使用 Google 登录", "Google でログイン", "Accedi con Google", "Войти через Google" } },
            { "sign_out",          new[] { "Sign Out", "로그아웃", "Se déconnecter", "Cerrar sesión", "Abmelden", "Sair", "退出登录", "ログアウト", "Esci", "Выйти" } },
            { "sign_out_confirm",  new[] { "Tap again to sign out", "한 번 더 누르면 로그아웃", "Touchez à nouveau pour quitter", "Toca otra vez para salir", "Zum Abmelden erneut tippen", "Toque novamente para sair", "再次点按退出", "もう一度押すとログアウト", "Tocca di nuovo per uscire", "Нажмите ещё раз для выхода" } },
            { "sign_out_info",     new[] { "Your progress is saved in the cloud. This device starts again as a guest.", "진행 상황은 클라우드에 저장됩니다. 이 기기는 게스트로 다시 시작합니다.", "Votre progression est dans le cloud. Cet appareil repart en invité.", "Tu progreso está en la nube. Este dispositivo empieza como invitado.", "Dein Fortschritt ist in der Cloud. Dieses Gerät startet als Gast neu.", "Seu progresso está na nuvem. Este aparelho recomeça como convidado.", "进度已保存在云端。此设备将以游客身份重新开始。", "進行状況はクラウドに保存されます。この端末はゲストで再開します。", "I progressi sono nel cloud. Questo dispositivo riparte come ospite.", "Прогресс сохранён в облаке. Устройство начнёт заново как гость." } },
            { "last_sync",         new[] { "Last sync", "마지막 동기화", "Dernière synchro", "Última sincronización", "Letzte Synchronisierung", "Última sincronização", "上次同步", "最終同期", "Ultima sincronizzazione", "Последняя синхронизация" } },
            { "never",             new[] { "Never", "없음", "Jamais", "Nunca", "Nie", "Nunca", "从未", "なし", "Mai", "Никогда" } },
            { "signed_in",         new[] { "Signed In", "로그인됨", "Connecté", "Sesión iniciada", "Angemeldet", "Conectado", "已登录", "ログイン済み", "Accesso eseguito", "Вход выполнен" } },
            { "player_id",         new[] { "Player ID", "플레이어 ID", "ID joueur", "ID de jugador", "Spieler-ID", "ID do jogador", "玩家ID", "プレイヤーID", "ID giocatore", "ID игрока" } },
            { "syncing_data",      new[] { "Syncing Data...", "데이터 동기화 중...", "Synchronisation...", "Sincronizando datos...", "Daten werden synchronisiert...", "Sincronizando dados...", "正在同步数据…", "データ同期中…", "Sincronizzazione dati...", "Синхронизация данных..." } },
            { "data_synced",       new[] { "Data Synced Successfully!", "데이터 동기화 완료!", "Données synchronisées !", "¡Datos sincronizados!", "Daten erfolgreich synchronisiert!", "Dados sincronizados!", "数据同步成功！", "データを同期しました！", "Dati sincronizzati!", "Данные синхронизированы!" } },
            { "cloud_signing_in",  new[] { "Signing In...", "로그인 중...", "Connexion...", "Iniciando sesión...", "Anmeldung...", "Entrando...", "正在登录…", "ログイン中…", "Accesso...", "Вход..." } },
            { "sign_in",           new[] { "Sign In", "로그인", "Connexion", "Iniciar sesión", "Anmelden", "Entrar", "登录", "ログイン", "Accedi", "Войти" } },
            { "home",            new[] { "Home", "홈", "Accueil", "Inicio", "Start", "Início", "主页", "ホーム", "Home", "Главная" } },
            { "events",          new[] { "Events", "이벤트", "Événements", "Eventos", "Events", "Eventos", "活动", "イベント", "Eventi", "События" } },
            { "team",            new[] { "Team", "팀", "Équipe", "Equipo", "Team", "Equipe", "团队", "チーム", "Squadra", "Команда" } },
            { "soon_title",      new[] { "Coming Soon", "출시 예정", "Bientôt", "Próximamente", "Demnächst", "Em breve", "即将推出", "近日公開", "Prossimamente", "Скоро" } },
            { "rank_sub",        new[] { "Compete with players around the world!", "전 세계 플레이어와 경쟁하세요!", "Affrontez des joueurs du monde entier !", "¡Compite con jugadores de todo el mundo!", "Tritt gegen Spieler aus aller Welt an!", "Dispute com jogadores do mundo todo!", "与全世界的玩家一较高下！", "世界中のプレイヤーと競い合おう！", "Sfida giocatori di tutto il mondo!", "Соревнуйтесь с игроками со всего мира!" } },
            { "rank_card",       new[] { "Leaderboards are on the way", "리더보드가 곧 찾아옵니다", "Les classements arrivent bientôt", "Las clasificaciones están en camino", "Ranglisten sind unterwegs", "Os rankings estão a caminho", "排行榜即将上线", "ランキングは近日登場", "Le classifiche stanno arrivando", "Таблицы лидеров уже в пути" } },
            { "team_sub",        new[] { "Build your team and play together!", "팀을 만들어 함께 플레이하세요!", "Formez votre équipe et jouez ensemble !", "¡Forma tu equipo y jugad juntos!", "Gründe dein Team und spielt zusammen!", "Monte sua equipe e jogue junto!", "组建团队，一起游戏！", "チームを作って一緒に遊ぼう！", "Crea la tua squadra e giocate insieme!", "Соберите команду и играйте вместе!" } },
            { "idle_title",      new[] { "ARE YOU STILL THERE?", "아직 계세요?", "VOUS ÊTES LÀ ?", "¿SIGUES AHÍ?", "BIST DU NOCH DA?", "AINDA ESTÁ AÍ?", "你还在吗？", "まだいますか？", "SEI ANCORA LÌ?", "ВЫ ЕЩЁ ЗДЕСЬ?" } },
            { "idle_message",    new[] { "Are you still there?", "아직 계세요?", "Vous êtes toujours là ?", "¿Sigues ahí?", "Bist du noch da?", "Você ainda está aí?", "你还在吗？", "まだいますか？", "Sei ancora lì?", "Вы ещё здесь?" } },
            { "idle_yes",        new[] { "YES", "네", "OUI", "SÍ", "JA", "SIM", "在", "はい", "SÌ", "ДА" } },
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

        /// <summary>Switches by language code (cloud sync); an unknown code changes nothing.</summary>
        public static void SetByCode(string code)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Code == code)
                    Set(i);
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
