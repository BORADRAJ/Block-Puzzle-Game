using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>One account's cloud copy as it was read.</summary>
    public sealed class CloudCopy
    {
        public PlayerData data;                    // null: the account has no cloud copy yet
        public Dictionary<string, object> raw;     // every field, including ones this version does not know
        public string updateTime;                  // Firestore's own version stamp, used so writes never race
        public long revision;
        public int schema;

        /// <summary>The account's public player number (0: not assigned yet).</summary>
        public long PlayerId => CloudJson.Long(CloudJson.Map(raw, "Profile"), "playerId");

        /// <summary>The last upload this device made, as recorded by the cloud.</summary>
        public string LastOpOf(string deviceId) => CloudJson.Str(CloudJson.Map(CloudJson.Map(CloudJson.Map(raw, "SyncMetadata"),
            "devices"), deviceId), "op");
    }

    /// <summary>
    /// Reads and writes Players/{uid} in Cloud Firestore. The whole profile is one document, so a save is all-or-nothing.
    /// A write only succeeds if nobody changed the document since it was read.
    /// </summary>
    public static class CloudSaveManager
    {
        private const int MaxDevices = 10;

        public static async Task<(CloudResponse response, CloudCopy copy)> Read(string uid)
        {
            CloudResponse r = await Authorized("GET", CloudConfig.StoreUrl + "/Players/" + uid, null);
            if (r.error == CloudError.NotFound)
                return (new CloudResponse(), new CloudCopy());
            if (!r.Ok)
                return (r, null);

            Dictionary<string, object> raw = DecodeFields(CloudJson.Map(r.json, "fields"));
            Dictionary<string, object> meta = CloudJson.Map(raw, "SyncMetadata");
            return (r, new CloudCopy
            {
                raw = raw,
                data = PlayerData.FromMap(raw),
                updateTime = CloudJson.Str(r.json, "updateTime"),
                revision = CloudJson.Long(meta, "revision"),
                schema = CloudJson.Int(meta, "schemaVersion"),
            });
        }

        /// <summary>Writes <paramref name="data"/> on top of <paramref name="read"/>; Conflict if the cloud changed since.</summary>
        public static Task<CloudResponse> Write(string uid, string displayName, PlayerData data, CloudCopy read, string deviceId,
            string opId)
        {
            Dictionary<string, object> doc = read.raw != null ? new Dictionary<string, object>(read.raw) : new Dictionary<string, object>();
            foreach (KeyValuePair<string, object> group in data.ToMap())
                doc[group.Key] = Combine(CloudJson.Map(doc, group.Key), (Dictionary<string, object>)group.Value);
            if (!CloudJson.Map(doc, "Currency").ContainsKey("purchasedCoins"))
                CloudJson.Map(doc, "Currency")["purchasedCoins"] = 0L; // written by a trusted server only, see the rules
            doc["Collections"] = CollectionSummary.For(data);

            Dictionary<string, object> profile = Combine(CloudJson.Map(doc, "Profile"), new Dictionary<string, object>
            {
                ["uid"] = uid, ["displayName"] = displayName ?? string.Empty,
            });
            doc["Profile"] = profile;

            Dictionary<string, object> oldMeta = CloudJson.Map(doc, "SyncMetadata");
            Dictionary<string, object> devices = new Dictionary<string, object>(CloudJson.Map(oldMeta, "devices") ?? new Dictionary<string, object>());
            devices[deviceId] = new Dictionary<string, object> { ["op"] = opId, ["at"] = LocalSaveManager.UtcSeconds() };
            if (devices.Count > MaxDevices)
                devices = devices.OrderByDescending(d => d.Key == deviceId ? long.MaxValue : CloudJson.Long(d.Value as Dictionary<string, object>, "at"))
                    .Take(MaxDevices).ToDictionary(d => d.Key, d => d.Value);
            doc["SyncMetadata"] = Combine(oldMeta, new Dictionary<string, object>
            {
                ["schemaVersion"] = (long)PlayerData.SchemaVersion,
                ["revision"] = read.revision + 1,
                ["lastDevice"] = deviceId,
                ["devices"] = devices,
            });

            List<object> stamps = new List<object> { ServerTime("SyncMetadata.updatedAt"), ServerTime("Profile.lastSyncAt") };
            bool isNew = string.IsNullOrEmpty(read.updateTime);
            if (isNew)
                stamps.Add(ServerTime("Profile.createdAt"));

            string body = CloudJson.Write(new Dictionary<string, object>
            {
                ["writes"] = new List<object>
                {
                    new Dictionary<string, object>
                    {
                        ["update"] = new Dictionary<string, object>
                        {
                            ["name"] = CloudConfig.DocumentsPath + "/Players/" + uid,
                            ["fields"] = EncodeFields(doc),
                        },
                        ["updateTransforms"] = stamps,
                        ["currentDocument"] = isNew
                            ? new Dictionary<string, object> { ["exists"] = false }
                            : new Dictionary<string, object> { ["updateTime"] = read.updateTime },
                    },
                },
            });
            return Authorized("POST", CloudConfig.StoreUrl + ":commit", body);
        }

        // ---------------------------------------------------------------- public player number

        private const int MaxClaimAttempts = 8;

        /// <summary>
        /// Gives the account the next public player number (#1, #2, ...), once. In one all-or-nothing write: the shared
        /// counter goes up by one, PlayerIds/{n} records which account owns n, and n is stamped on the account's profile.
        /// The Firestore rules check every part, so a number can belong to one account only and an account gets one
        /// number only. Returns the number, or 0 if it could not be claimed now (it is tried again at the next sync).
        /// The number is for display; the account is still identified by its UID.
        /// </summary>
        public static async Task<long> ClaimPlayerId(string uid)
        {
            for (int attempt = 0; attempt < MaxClaimAttempts; attempt++)
            {
                if (attempt > 0)
                    await Task.Delay(UnityEngine.Random.Range(100, 400) * attempt);

                (CloudResponse read, CloudCopy mine) = await Read(uid);
                if (!read.Ok || mine.data == null)
                    return 0;
                if (mine.PlayerId > 0)
                    return mine.PlayerId; // already has one (another device claimed it)

                CloudResponse counter = await Authorized("GET", CloudConfig.StoreUrl + "/Meta/players", null);
                bool first = counter.error == CloudError.NotFound;
                if (!counter.Ok && !first)
                    return 0;
                long next = first ? 1 : CloudJson.Long(CloudJson.Map(CloudJson.Map(counter.json, "fields"), "next"), "integerValue", 0);
                if (next <= 0)
                    long.TryParse(CloudJson.Str(CloudJson.Map(CloudJson.Map(counter.json, "fields"), "next"), "integerValue"), out next);
                if (next <= 0)
                    return 0;

                string number = next.ToString(CultureInfo.InvariantCulture);
                string body = CloudJson.Write(new Dictionary<string, object>
                {
                    ["writes"] = new List<object>
                    {
                        new Dictionary<string, object>
                        {
                            ["update"] = new Dictionary<string, object>
                            {
                                ["name"] = CloudConfig.DocumentsPath + "/Meta/players",
                                ["fields"] = EncodeFields(new Dictionary<string, object> { ["next"] = next + 1 }),
                            },
                            ["currentDocument"] = first
                                ? new Dictionary<string, object> { ["exists"] = false }
                                : new Dictionary<string, object> { ["updateTime"] = CloudJson.Str(counter.json, "updateTime") },
                        },
                        new Dictionary<string, object>
                        {
                            ["update"] = new Dictionary<string, object>
                            {
                                ["name"] = CloudConfig.DocumentsPath + "/PlayerIds/" + number,
                                ["fields"] = EncodeFields(new Dictionary<string, object> { ["uid"] = uid }),
                            },
                            ["currentDocument"] = new Dictionary<string, object> { ["exists"] = false },
                        },
                        new Dictionary<string, object>
                        {
                            ["update"] = new Dictionary<string, object>
                            {
                                ["name"] = CloudConfig.DocumentsPath + "/Players/" + uid,
                                ["fields"] = EncodeFields(new Dictionary<string, object>
                                {
                                    ["Profile"] = new Dictionary<string, object> { ["playerId"] = next },
                                }),
                            },
                            ["updateMask"] = new Dictionary<string, object> { ["fieldPaths"] = new List<object> { "Profile.playerId" } },
                            ["currentDocument"] = new Dictionary<string, object> { ["updateTime"] = mine.updateTime },
                        },
                    },
                });
                CloudResponse claim = await Authorized("POST", CloudConfig.StoreUrl + ":commit", body);
                if (claim.Ok)
                    return next;
                // Another player took this number, or this profile changed: read again and take the next one. The rules
                // look at the counter before Firestore compares versions, so a race can also arrive as Forbidden.
                if (claim.error != CloudError.Conflict && claim.error != CloudError.Forbidden && claim.error != CloudError.Busy)
                {
                    UnityEngine.Debug.LogWarning("[CloudSave] Player number not claimed: " + claim.error + " " + claim.message);
                    return 0;
                }
            }
            return 0;
        }

        private static async Task<CloudResponse> Authorized(string method, string url, string body)
        {
            for (int attempt = 0; ; attempt++)
            {
                CloudResponse token = await AuthenticationManager.GetToken(attempt > 0);
                if (!token.Ok)
                    return token;
                CloudResponse r = await CloudHttp.Send(method, url, body, "application/json", token.message);
                if (r.error != CloudError.Unauthorized || attempt > 0)
                    return r;
            }
        }

        /// <summary>Keeps fields that another game version or the server wrote.</summary>
        private static Dictionary<string, object> Combine(Dictionary<string, object> old, Dictionary<string, object> now)
        {
            Dictionary<string, object> result = old != null ? new Dictionary<string, object>(old) : new Dictionary<string, object>();
            foreach (KeyValuePair<string, object> pair in now)
                result[pair.Key] = pair.Value;
            return result;
        }

        private static Dictionary<string, object> ServerTime(string field) => new Dictionary<string, object>
        {
            ["fieldPath"] = field, ["setToServerValue"] = "REQUEST_TIME",
        };

        // ---------------------------------------------------------------- Firestore value format

        private sealed class Timestamp
        {
            public string text;
        }

        private static Dictionary<string, object> EncodeFields(Dictionary<string, object> map)
        {
            Dictionary<string, object> fields = new Dictionary<string, object>();
            foreach (KeyValuePair<string, object> pair in map)
                fields[pair.Key] = Encode(pair.Value);
            return fields;
        }

        private static Dictionary<string, object> Encode(object value)
        {
            switch (value)
            {
                case null: return One("nullValue", null);
                case bool b: return One("booleanValue", b);
                case int n: return One("integerValue", n.ToString(CultureInfo.InvariantCulture));
                case long l: return One("integerValue", l.ToString(CultureInfo.InvariantCulture));
                case double d: return One("doubleValue", d);
                case string s: return One("stringValue", s);
                case Timestamp t: return One("timestampValue", t.text);
                case Dictionary<string, object> map:
                    return One("mapValue", new Dictionary<string, object> { ["fields"] = EncodeFields(map) });
                case List<object> list:
                    return One("arrayValue", new Dictionary<string, object> { ["values"] = list.Select(v => (object)Encode(v)).ToList() });
                default: throw new FormatException("Cannot store " + value.GetType());
            }
        }

        private static Dictionary<string, object> One(string type, object value) => new Dictionary<string, object> { [type] = value };

        private static Dictionary<string, object> DecodeFields(Dictionary<string, object> fields)
        {
            Dictionary<string, object> map = new Dictionary<string, object>();
            if (fields != null)
                foreach (KeyValuePair<string, object> pair in fields)
                    map[pair.Key] = Decode(pair.Value as Dictionary<string, object>);
            return map;
        }

        private static object Decode(Dictionary<string, object> value)
        {
            if (value == null)
                return null;
            foreach (KeyValuePair<string, object> v in value)
            {
                switch (v.Key)
                {
                    case "integerValue":
                        return long.TryParse(v.Value as string, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l) ? l : 0L;
                    case "timestampValue": return new Timestamp { text = v.Value as string };
                    case "mapValue": return DecodeFields(CloudJson.Map(v.Value as Dictionary<string, object>, "fields"));
                    case "arrayValue":
                        return v.Value is Dictionary<string, object> a && a.TryGetValue("values", out object list) && list is List<object> items
                            ? items.Select(x => Decode(x as Dictionary<string, object>)).ToList()
                            : new List<object>();
                    default: return v.Value;
                }
            }
            return null;
        }
    }

    /// <summary>Collection progress for the profile. It follows from the level, so it is written for reading, never merged.</summary>
    internal static class CollectionSummary
    {
        public static Dictionary<string, object> For(PlayerData data)
        {
            long unlocked = 0, completed = 0, percent = 0;
            LevelManager levels = LevelManager.Instance;
            if (levels != null && levels.levelCollections != null)
            {
                int start = 1;
                foreach (LevelCollection collection in levels.levelCollections)
                {
                    int count = collection != null && collection.levels != null ? collection.levels.Count : 0;
                    if (count == 0)
                        continue;
                    int done = Math.Min(count, Math.Max(0, data.currentLevel - start));
                    if (data.currentLevel >= start) { unlocked++; percent = done * 100L / count; }
                    if (done == count) completed++;
                    start += count;
                }
            }
            return new Dictionary<string, object>
            {
                ["unlocked"] = unlocked, ["completed"] = completed, ["currentPercent"] = percent,
            };
        }
    }
}
