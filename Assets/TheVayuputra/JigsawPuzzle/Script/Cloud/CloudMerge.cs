using System;
using System.Collections.Generic;
using System.Linq;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>
    /// How two copies of a player's game become one. Pure code, no Unity and no network.
    ///
    ///  Levels, unlocks      : the furthest of both. Never go back.
    ///  Coins, boosters      : cloud + what changed on this device since its last sync. Balances are never added together.
    ///  One-time rewards     : each reward counts once per account. If another device already took the same one, this
    ///                         device's coins / boosters from it are taken out of its change.
    ///  Reward timers, days  : the later claim, so a reward cannot be claimed again on another device.
    ///  Settings             : this device's value if it was changed here since the last sync, otherwise the cloud's.
    ///  No common base       : (first sign-in on a device with an existing cloud profile, or restored app data) the higher
    ///                         balance. Nothing is lost and nothing is doubled.
    /// </summary>
    public static class CloudMerge
    {
        private const int MaxClaims = 120;
        private const string LevelPrefix = "level:";

        /// <param name="baseData">What cloud and this device agreed on at the last sync (null: never).</param>
        public static PlayerData Merge(PlayerData baseData, PlayerData local, PlayerData cloud, IList<RewardGrant> grants)
        {
            if (cloud == null)
                return WithClaims(local.Clone(), null, grants);

            PlayerData m = cloud.Clone();
            m.currentLevel = Math.Max(local.currentLevel, cloud.currentLevel);
            m.completedLevel = Math.Max(local.completedLevel, cloud.completedLevel);
            // Piggy bank: counted levels and broken milestones only grow.
            m.piggyLevels = Math.Max(local.piggyLevels, cloud.piggyLevels);
            m.piggyClaimed = Math.Max(local.piggyClaimed, cloud.piggyClaimed);

            if (baseData == null)
            {
                m.coins = Math.Max(local.coins, cloud.coins);
                m.hints = Math.Max(local.hints, cloud.hints);
            }
            else
            {
                int coinChange = local.coins - baseData.coins, hintChange = local.hints - baseData.hints;
                if (grants != null)
                {
                    foreach (RewardGrant grant in grants)
                    {
                        if (!TakenElsewhere(grant, baseData, cloud))
                            continue;
                        coinChange -= grant.coins;
                        hintChange -= grant.hints;
                    }
                }
                m.coins = Add(cloud.coins, coinChange);
                m.hints = Add(cloud.hints, hintChange);
            }

            // Daily reward: the later day; on the same day the longer streak.
            if (local.dailyLastDay > cloud.dailyLastDay)
            {
                m.dailyLastDay = local.dailyLastDay;
                m.dailyStreak = local.dailyStreak;
            }
            else if (local.dailyLastDay == cloud.dailyLastDay)
            {
                m.dailyStreak = Math.Max(local.dailyStreak, cloud.dailyStreak);
            }

            m.freeCoinsAtTicks = Math.Max(local.freeCoinsAtTicks, cloud.freeCoinsAtTicks);
            m.spinDay = Math.Max(local.spinDay, cloud.spinDay);

            if (local.adDay > cloud.adDay)
            {
                m.adDay = local.adDay;
                m.adCount = local.adCount;
            }
            else if (local.adDay == cloud.adDay)
            {
                m.adCount = Math.Max(local.adCount, cloud.adCount);
            }

            if (local.playDay > cloud.playDay)
            {
                m.playDay = local.playDay;
                m.playSeconds = local.playSeconds;
                m.playClaimed = local.playClaimed;
            }
            else if (local.playDay == cloud.playDay)
            {
                m.playSeconds = Math.Max(local.playSeconds, cloud.playSeconds);
                m.playClaimed = local.playClaimed | cloud.playClaimed;
            }

            if (baseData != null)
            {
                if (local.music != baseData.music) m.music = local.music;
                if (local.sound != baseData.sound) m.sound = local.sound;
                if (local.vibration != baseData.vibration) m.vibration = local.vibration;
                if (local.language != baseData.language) m.language = local.language;
            }

            return WithClaims(m, local.claims, grants);
        }

        /// <summary>True when the account already received this reward on another device.</summary>
        private static bool TakenElsewhere(RewardGrant grant, PlayerData baseData, PlayerData cloud)
        {
            if (grant.id.StartsWith(LevelPrefix, StringComparison.Ordinal) &&
                int.TryParse(grant.id.Substring(LevelPrefix.Length), out int level))
                return cloud.currentLevel > level && baseData.currentLevel <= level;
            return cloud.claims.ContainsKey(grant.id) && !baseData.claims.ContainsKey(grant.id);
        }

        private static PlayerData WithClaims(PlayerData m, Dictionary<string, long> more, IList<RewardGrant> grants)
        {
            if (more != null)
                foreach (KeyValuePair<string, long> claim in more)
                    if (!m.claims.ContainsKey(claim.Key))
                        m.claims[claim.Key] = claim.Value;
            if (grants != null)
                foreach (RewardGrant grant in grants) // finished levels are already covered by the level itself
                    if (!grant.id.StartsWith(LevelPrefix, StringComparison.Ordinal) && !m.claims.ContainsKey(grant.id))
                        m.claims[grant.id] = grant.at;
            if (m.claims.Count > MaxClaims)
                m.claims = m.claims.OrderByDescending(c => c.Value).ThenBy(c => c.Key, StringComparer.Ordinal)
                    .Take(MaxClaims).ToDictionary(c => c.Key, c => c.Value);
            return m;
        }

        private static int Add(int value, int change)
        {
            long sum = (long)value + change;
            return sum < 0 ? 0 : sum > int.MaxValue ? int.MaxValue : (int)sum;
        }
    }
}
