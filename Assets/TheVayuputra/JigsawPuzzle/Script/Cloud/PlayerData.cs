using System;
using System.Collections.Generic;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// One player's saved game, independent of where it is stored. <see cref="SchemaVersion"/> is written with every
    /// copy: a newer cloud copy is never overwritten by an older game.
    /// </summary>
    public sealed class PlayerData
    {
        public const int SchemaVersion = 1;

        // Game progress
        public int currentLevel = 1;     // highest unlocked level
        public int completedLevel = 1;

        // Piggy bank: levels it has counted (-1: a save from before the piggy) and the last milestone broken
        public int piggyLevels = -1;
        public int piggyClaimed;

        // Currency and boosters
        public int coins;
        public int hints;

        // Rewards (days are local calendar day numbers, like the reward services use)
        public int dailyLastDay = int.MinValue;
        public int dailyStreak;
        public long freeCoinsAtTicks;
        public int adDay = int.MinValue;
        public int adCount;
        public int spinDay = int.MinValue;
        public int playDay = int.MinValue;
        public int playSeconds;
        public int playClaimed;          // bit mask of claimed play-time tiers of playDay

        // Settings
        public bool music = true;
        public bool sound = true;
        public bool vibration = true;
        public string language = "en";

        /// <summary>Recent one-time rewards already granted to this account (id to UTC seconds).</summary>
        public Dictionary<string, long> claims = new Dictionary<string, long>();

        public PlayerData Clone() => FromMap(ToMap());

        // ---------------------------------------------------------------- storage

        /// <summary>The stored shape, grouped like the cloud document.</summary>
        public Dictionary<string, object> ToMap()
        {
            Dictionary<string, object> claimMap = new Dictionary<string, object>();
            foreach (KeyValuePair<string, long> claim in claims)
                claimMap[claim.Key] = claim.Value;

            return new Dictionary<string, object>
            {
                ["GameProgress"] = new Dictionary<string, object>
                {
                    ["currentLevel"] = (long)currentLevel,
                    ["highestUnlockedLevel"] = (long)currentLevel,
                    ["completedLevels"] = (long)completedLevel,
                },
                ["Currency"] = new Dictionary<string, object> { ["coins"] = (long)coins },
                ["Boosters"] = new Dictionary<string, object> { ["hint"] = (long)hints },
                ["Rewards"] = new Dictionary<string, object>
                {
                    ["dailyLastDay"] = (long)dailyLastDay,
                    ["dailyStreak"] = (long)dailyStreak,
                    ["freeCoinsAtTicks"] = freeCoinsAtTicks,
                    ["adDay"] = (long)adDay,
                    ["adCount"] = (long)adCount,
                    ["spinDay"] = (long)spinDay,
                    ["playDay"] = (long)playDay,
                    ["playSeconds"] = (long)playSeconds,
                    ["playClaimed"] = (long)playClaimed,
                    // Piggy bank (inside Rewards: the published security rules allow extra Rewards fields).
                    ["piggyLevels"] = (long)piggyLevels,
                    ["piggyClaimed"] = (long)piggyClaimed,
                    ["claims"] = claimMap,
                },
                ["Settings"] = new Dictionary<string, object>
                {
                    ["music"] = music,
                    ["sound"] = sound,
                    ["vibration"] = vibration,
                    ["language"] = language ?? "en",
                },
            };
        }

        public static PlayerData FromMap(Dictionary<string, object> map)
        {
            if (map == null)
                return null;
            Dictionary<string, object> progress = CloudJson.Map(map, "GameProgress");
            Dictionary<string, object> rewards = CloudJson.Map(map, "Rewards");
            Dictionary<string, object> settings = CloudJson.Map(map, "Settings");

            PlayerData d = new PlayerData
            {
                currentLevel = Math.Max(1, CloudJson.Int(progress, "currentLevel", 1)),
                completedLevel = Math.Max(0, CloudJson.Int(progress, "completedLevels", 1)),
                coins = Math.Max(0, CloudJson.Int(CloudJson.Map(map, "Currency"), "coins")),
                piggyLevels = CloudJson.Int(rewards, "piggyLevels", -1),
                piggyClaimed = Math.Max(0, CloudJson.Int(rewards, "piggyClaimed")),
                hints = Math.Max(0, CloudJson.Int(CloudJson.Map(map, "Boosters"), "hint")),
                dailyLastDay = CloudJson.Int(rewards, "dailyLastDay", int.MinValue),
                dailyStreak = CloudJson.Int(rewards, "dailyStreak"),
                freeCoinsAtTicks = CloudJson.Long(rewards, "freeCoinsAtTicks"),
                adDay = CloudJson.Int(rewards, "adDay", int.MinValue),
                adCount = CloudJson.Int(rewards, "adCount"),
                spinDay = CloudJson.Int(rewards, "spinDay", int.MinValue),
                playDay = CloudJson.Int(rewards, "playDay", int.MinValue),
                playSeconds = CloudJson.Int(rewards, "playSeconds"),
                playClaimed = CloudJson.Int(rewards, "playClaimed"),
                music = CloudJson.Bool(settings, "music", true),
                sound = CloudJson.Bool(settings, "sound", true),
                vibration = CloudJson.Bool(settings, "vibration", true),
                language = CloudJson.Str(settings, "language", "en"),
            };
            Dictionary<string, object> claimMap = CloudJson.Map(rewards, "claims");
            if (claimMap != null)
                foreach (string id in claimMap.Keys)
                    d.claims[id] = CloudJson.Long(claimMap, id);
            return d;
        }

        /// <summary>True when the two differ in anything worth an upload on its own (play time alone is not).</summary>
        public bool DiffersFrom(PlayerData o)
        {
            return o == null || currentLevel != o.currentLevel || completedLevel != o.completedLevel || coins != o.coins ||
                   piggyLevels != o.piggyLevels || piggyClaimed != o.piggyClaimed ||
                   hints != o.hints || dailyLastDay != o.dailyLastDay || dailyStreak != o.dailyStreak ||
                   freeCoinsAtTicks != o.freeCoinsAtTicks || adDay != o.adDay || adCount != o.adCount ||
                   spinDay != o.spinDay || playDay != o.playDay || playClaimed != o.playClaimed || music != o.music ||
                   sound != o.sound || vibration != o.vibration || language != o.language || claims.Count != o.claims.Count;
        }
    }

    /// <summary>A reward granted on this device since the last successful sync.</summary>
    public sealed class RewardGrant
    {
        public string id;
        public int coins;
        public int hints;
        public long at;
    }
}
