namespace JigsawPuzzleGame
{
    /// <summary>
    /// Texts of the three daily reminders, in every game language (same order as <see cref="LanguageManager.All"/>).
    /// Each slot has several variations; Android picks one at random, never the same twice in a row.
    /// </summary>
    public static class NotificationMessages
    {
        // [language][slot: 0 morning, 1 afternoon, 2 evening][variation] = { title, body }
        public static readonly string[][][][] Table =
        {
            // English
            new[]
            {
                new[]
                {
                    new[] { "Good Morning! ☀️", "Your puzzles are waiting! Start your day with a fun challenge." },
                    new[] { "Rise and Shine! 🌅", "A fresh picture is ready to be pieced together. Let's go!" },
                    new[] { "Morning Puzzle Time! 🧩", "Wake up your brain with a relaxing jigsaw before the day begins." },
                },
                new[]
                {
                    new[] { "Time for a Puzzle Break! 🧩", "Come back and enjoy exciting puzzles and daily rewards!" },
                    new[] { "Lunch Break Puzzle! 🍀", "Take a few minutes to relax and finish a beautiful picture." },
                    new[] { "Rewards Are Waiting! 🎁", "Your daily rewards and challenges are ready. Come and collect them!" },
                },
                new[]
                {
                    new[] { "Your Evening Puzzle Awaits! ⭐", "Don't miss your daily rewards. Come back and complete another level!" },
                    new[] { "Unwind with a Puzzle! 🌙", "End your day calmly. One more picture is waiting for you." },
                    new[] { "Keep Your Streak Going! 🔥", "Complete a level tonight and keep the fun going!" },
                },
            },
            // Korean
            new[]
            {
                new[]
                {
                    new[] { "좋은 아침이에요! ☀️", "퍼즐이 기다리고 있어요! 즐거운 도전으로 하루를 시작하세요." },
                    new[] { "상쾌한 아침! 🌅", "새로운 그림이 완성을 기다리고 있어요. 시작해 볼까요?" },
                    new[] { "아침 퍼즐 시간! 🧩", "하루를 시작하기 전에 편안한 직소 퍼즐로 머리를 깨워 보세요." },
                },
                new[]
                {
                    new[] { "퍼즐 휴식 시간! 🧩", "돌아와서 신나는 퍼즐과 일일 보상을 즐기세요!" },
                    new[] { "점심시간 퍼즐! 🍀", "잠시 쉬면서 아름다운 그림을 완성해 보세요." },
                    new[] { "보상이 기다려요! 🎁", "일일 보상과 도전 과제가 준비됐어요. 받으러 오세요!" },
                },
                new[]
                {
                    new[] { "저녁 퍼즐이 기다려요! ⭐", "일일 보상을 놓치지 마세요. 돌아와서 레벨을 하나 더 완료하세요!" },
                    new[] { "퍼즐로 휴식을! 🌙", "편안하게 하루를 마무리하세요. 그림 하나가 더 기다리고 있어요." },
                    new[] { "연속 기록을 이어가세요! 🔥", "오늘 밤 레벨을 완료하고 즐거움을 이어가세요!" },
                },
            },
            // French
            new[]
            {
                new[]
                {
                    new[] { "Bonjour ! ☀️", "Vos puzzles vous attendent ! Commencez la journée par un défi amusant." },
                    new[] { "Debout, c'est l'heure ! 🌅", "Une nouvelle image n'attend que vous. C'est parti !" },
                    new[] { "Puzzle du matin ! 🧩", "Réveillez votre esprit avec un puzzle relaxant avant de commencer la journée." },
                },
                new[]
                {
                    new[] { "Pause puzzle ! 🧩", "Revenez profiter de puzzles passionnants et de récompenses quotidiennes !" },
                    new[] { "Puzzle de midi ! 🍀", "Prenez quelques minutes pour vous détendre et terminer une belle image." },
                    new[] { "Des récompenses vous attendent ! 🎁", "Vos récompenses et défis du jour sont prêts. Venez les récupérer !" },
                },
                new[]
                {
                    new[] { "Votre puzzle du soir vous attend ! ⭐", "Ne manquez pas vos récompenses du jour. Revenez terminer un autre niveau !" },
                    new[] { "Détendez-vous avec un puzzle ! 🌙", "Finissez la journée en douceur : une nouvelle image vous attend." },
                    new[] { "Gardez votre série ! 🔥", "Terminez un niveau ce soir et prolongez le plaisir !" },
                },
            },
            // Spanish
            new[]
            {
                new[]
                {
                    new[] { "¡Buenos días! ☀️", "¡Tus puzles te esperan! Empieza el día con un reto divertido." },
                    new[] { "¡Arriba! 🌅", "Una imagen nueva está lista para armarse. ¡Vamos!" },
                    new[] { "¡Puzle matutino! 🧩", "Despierta tu mente con un puzle relajante antes de empezar el día." },
                },
                new[]
                {
                    new[] { "¡Hora de un descanso con puzles! 🧩", "¡Vuelve y disfruta de puzles emocionantes y recompensas diarias!" },
                    new[] { "¡Puzle a mediodía! 🍀", "Tómate unos minutos para relajarte y completar una bonita imagen." },
                    new[] { "¡Te esperan recompensas! 🎁", "Tus recompensas y retos diarios están listos. ¡Ven a recogerlos!" },
                },
                new[]
                {
                    new[] { "¡Tu puzle de la noche te espera! ⭐", "No te pierdas tus recompensas diarias. ¡Vuelve y completa otro nivel!" },
                    new[] { "¡Relájate con un puzle! 🌙", "Termina el día con calma: otra imagen te está esperando." },
                    new[] { "¡Mantén tu racha! 🔥", "¡Completa un nivel esta noche y sigue divirtiéndote!" },
                },
            },
            // German
            new[]
            {
                new[]
                {
                    new[] { "Guten Morgen! ☀️", "Deine Puzzles warten! Starte mit einer lustigen Herausforderung in den Tag." },
                    new[] { "Aufgewacht! 🌅", "Ein neues Bild wartet darauf, zusammengesetzt zu werden. Los geht's!" },
                    new[] { "Morgen-Puzzle! 🧩", "Weck deinen Kopf mit einem entspannten Puzzle, bevor der Tag beginnt." },
                },
                new[]
                {
                    new[] { "Zeit für eine Puzzlepause! 🧩", "Komm zurück und genieße spannende Puzzles und tägliche Belohnungen!" },
                    new[] { "Puzzle zur Mittagspause! 🍀", "Nimm dir ein paar Minuten zum Entspannen und vollende ein schönes Bild." },
                    new[] { "Belohnungen warten! 🎁", "Deine täglichen Belohnungen und Herausforderungen sind bereit. Hol sie dir!" },
                },
                new[]
                {
                    new[] { "Dein Abend-Puzzle wartet! ⭐", "Verpasse nicht deine täglichen Belohnungen. Komm zurück und schaffe ein weiteres Level!" },
                    new[] { "Entspann dich mit einem Puzzle! 🌙", "Lass den Tag ruhig ausklingen. Ein weiteres Bild wartet auf dich." },
                    new[] { "Bleib dran! 🔥", "Schaffe heute Abend ein Level und halte den Spaß am Laufen!" },
                },
            },
            // Portuguese
            new[]
            {
                new[]
                {
                    new[] { "Bom dia! ☀️", "Seus quebra-cabeças estão esperando! Comece o dia com um desafio divertido." },
                    new[] { "Hora de acordar! 🌅", "Uma nova imagem está pronta para ser montada. Vamos lá!" },
                    new[] { "Quebra-cabeça da manhã! 🧩", "Desperte a mente com um quebra-cabeça relaxante antes de começar o dia." },
                },
                new[]
                {
                    new[] { "Hora de uma pausa! 🧩", "Volte e aproveite quebra-cabeças incríveis e recompensas diárias!" },
                    new[] { "Quebra-cabeça no almoço! 🍀", "Tire alguns minutos para relaxar e completar uma linda imagem." },
                    new[] { "Recompensas esperando! 🎁", "Suas recompensas e desafios diários estão prontos. Venha pegar!" },
                },
                new[]
                {
                    new[] { "Seu quebra-cabeça da noite espera! ⭐", "Não perca suas recompensas diárias. Volte e complete mais um nível!" },
                    new[] { "Relaxe com um quebra-cabeça! 🌙", "Termine o dia com calma: mais uma imagem está esperando por você." },
                    new[] { "Mantenha sua sequência! 🔥", "Complete um nível esta noite e continue a diversão!" },
                },
            },
            // Chinese
            new[]
            {
                new[]
                {
                    new[] { "早上好！☀️", "你的拼图在等你！用一个有趣的挑战开启新的一天吧。" },
                    new[] { "新的一天开始啦！🌅", "一幅新图片正等着你来拼。出发吧！" },
                    new[] { "晨间拼图时间！🧩", "在一天开始前，用轻松的拼图唤醒大脑。" },
                },
                new[]
                {
                    new[] { "拼图休息时间！🧩", "回来享受精彩的拼图和每日奖励吧！" },
                    new[] { "午休拼一拼！🍀", "花几分钟放松一下，完成一幅美丽的图片。" },
                    new[] { "奖励在等你！🎁", "每日奖励和挑战已准备好，快来领取吧！" },
                },
                new[]
                {
                    new[] { "晚间拼图等着你！⭐", "别错过每日奖励，回来再完成一关吧！" },
                    new[] { "用拼图放松一下！🌙", "平静地结束这一天，还有一幅图片在等你。" },
                    new[] { "保持连胜！🔥", "今晚完成一关，让乐趣继续！" },
                },
            },
            // Japanese
            new[]
            {
                new[]
                {
                    new[] { "おはようございます！☀️", "パズルが待っています！楽しいチャレンジで一日をスタートしましょう。" },
                    new[] { "朝ですよ！🌅", "新しい絵が完成を待っています。さあ始めましょう！" },
                    new[] { "朝のパズルタイム！🧩", "一日の始まりに、リラックスできるジグソーで頭を目覚めさせましょう。" },
                },
                new[]
                {
                    new[] { "パズルで一休み！🧩", "戻ってきて、ワクワクするパズルとデイリー報酬を楽しもう！" },
                    new[] { "お昼休みにパズル！🍀", "少しの時間でリラックスして、きれいな絵を完成させましょう。" },
                    new[] { "報酬が待っています！🎁", "デイリー報酬とチャレンジの準備ができました。受け取りに来てね！" },
                },
                new[]
                {
                    new[] { "夜のパズルが待っています！⭐", "デイリー報酬をお見逃しなく。戻ってもう1レベルクリアしよう！" },
                    new[] { "パズルでひと息！🌙", "穏やかに一日を締めくくりましょう。次の絵が待っています。" },
                    new[] { "連続記録を続けよう！🔥", "今夜もレベルをクリアして、楽しさを続けよう！" },
                },
            },
            // Italian
            new[]
            {
                new[]
                {
                    new[] { "Buongiorno! ☀️", "I tuoi puzzle ti aspettano! Inizia la giornata con una sfida divertente." },
                    new[] { "Sveglia! 🌅", "Una nuova immagine è pronta per essere composta. Si parte!" },
                    new[] { "Puzzle del mattino! 🧩", "Risveglia la mente con un puzzle rilassante prima di iniziare la giornata." },
                },
                new[]
                {
                    new[] { "Pausa puzzle! 🧩", "Torna a goderti puzzle entusiasmanti e ricompense giornaliere!" },
                    new[] { "Puzzle in pausa pranzo! 🍀", "Prenditi qualche minuto per rilassarti e completare una bella immagine." },
                    new[] { "Ricompense in attesa! 🎁", "Le tue ricompense e sfide giornaliere sono pronte. Vieni a prenderle!" },
                },
                new[]
                {
                    new[] { "Il tuo puzzle serale ti aspetta! ⭐", "Non perdere le ricompense giornaliere. Torna e completa un altro livello!" },
                    new[] { "Rilassati con un puzzle! 🌙", "Chiudi la giornata in tranquillità: un'altra immagine ti aspetta." },
                    new[] { "Continua la serie! 🔥", "Completa un livello stasera e continua a divertirti!" },
                },
            },
            // Russian
            new[]
            {
                new[]
                {
                    new[] { "Доброе утро! ☀️", "Ваши пазлы ждут! Начните день с весёлого испытания." },
                    new[] { "Пора просыпаться! 🌅", "Новая картинка ждёт, когда её соберут. Вперёд!" },
                    new[] { "Утренний пазл! 🧩", "Разбудите мозг расслабляющим пазлом перед началом дня." },
                },
                new[]
                {
                    new[] { "Время для пазл-перерыва! 🧩", "Возвращайтесь за увлекательными пазлами и ежедневными наградами!" },
                    new[] { "Пазл в обеденный перерыв! 🍀", "Отвлекитесь на пару минут и соберите красивую картинку." },
                    new[] { "Награды ждут! 🎁", "Ежедневные награды и задания готовы. Заходите за ними!" },
                },
                new[]
                {
                    new[] { "Вечерний пазл ждёт! ⭐", "Не пропустите ежедневные награды. Возвращайтесь и пройдите ещё один уровень!" },
                    new[] { "Отдохните с пазлом! 🌙", "Завершите день спокойно: вас ждёт ещё одна картинка." },
                    new[] { "Продолжайте серию! 🔥", "Пройдите уровень сегодня вечером и продолжайте веселье!" },
                },
            },
        };
    }
}
