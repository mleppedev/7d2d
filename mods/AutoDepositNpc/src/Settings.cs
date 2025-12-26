using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AutoDepositNpc
{
    internal static class Settings
    {
        private static string? _configPath;

        private static readonly HashSet<string> _blacklistItemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<int> _blacklistItemIds = new HashSet<int>();

        private static readonly HashSet<string> _allowedTraderNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static int Radius { get; private set; } = 36;
        internal static int YRadius { get; private set; } = 6;
        internal static bool FillExistingStacksOnly { get; private set; } = false;
        internal static bool OnlyPlayerStorage { get; private set; } = true;
        internal static string AllowedTraderEntityClassName { get; private set; } = "";

        internal static bool IsAllowedTraderName(string traderEntityClassName)
        {
            // Empty config means: allow any EntityTrader.
            if (_allowedTraderNames.Count == 0)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(traderEntityClassName))
            {
                return false;
            }

            return _allowedTraderNames.Contains(traderEntityClassName.Trim());
        }

        internal static bool IsBlacklisted(ItemStack stack)
        {
            if (stack.IsEmpty() || stack.count <= 0)
            {
                return false;
            }

            try
            {
                var id = stack.itemValue.GetItemId();
                if (_blacklistItemIds.Contains(id))
                {
                    return true;
                }

                var itemClass = stack.itemValue.ItemClass;
                if (itemClass != null)
                {
                    var name = itemClass.GetItemName();
                    if (!string.IsNullOrWhiteSpace(name) && _blacklistItemNames.Contains(name))
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // Ignore blacklist failures.
            }

            return false;
        }

        internal static void Init(Mod modInstance)
        {
            try
            {
                _configPath = Path.Combine(modInstance.Path, "Config", "settings.ini");
                Reload();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AutoDepositNpc] Settings init failed: {ex}");
            }
        }

        internal static void Reload()
        {
            if (string.IsNullOrWhiteSpace(_configPath) || !File.Exists(_configPath))
            {
                return;
            }

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLine in File.ReadAllLines(_configPath))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                {
                    continue;
                }

                var idx = line.IndexOf('=');
                if (idx <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, idx).Trim();
                var value = line.Substring(idx + 1).Trim();
                map[key] = value;
            }

            Radius = GetInt(map, "Radius", 12, min: 1, max: 40);
            YRadius = GetInt(map, "YRadius", 6, min: 0, max: 40);
            FillExistingStacksOnly = GetBool(map, "FillExistingStacksOnly", false);
            OnlyPlayerStorage = GetBool(map, "OnlyPlayerStorage", true);
            AllowedTraderEntityClassName = GetString(map, "AllowedTraderEntityClassName", "");

            _allowedTraderNames.Clear();
            AddCsvToSet(map, "AllowedTraderEntityClassName", _allowedTraderNames);

            _blacklistItemNames.Clear();
            _blacklistItemIds.Clear();
            AddCsvToSet(map, "BlacklistItemNames", _blacklistItemNames);
            AddCsvToSet(map, "BlacklistItemIds", _blacklistItemIds);
        }

        private static void AddCsvToSet(Dictionary<string, string> map, string key, HashSet<string> set)
        {
            if (!map.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            foreach (var part in raw.Split(','))
            {
                var value = part.Trim();
                if (value.Length == 0)
                {
                    continue;
                }

                set.Add(value);
            }
        }

        private static void AddCsvToSet(Dictionary<string, string> map, string key, HashSet<int> set)
        {
            if (!map.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            foreach (var part in raw.Split(','))
            {
                var token = part.Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                {
                    set.Add(id);
                }
            }
        }

        private static int GetInt(Dictionary<string, string> map, string key, int fallback, int min, int max)
        {
            if (!map.TryGetValue(key, out var s) || string.IsNullOrWhiteSpace(s))
            {
                return fallback;
            }

            if (!int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return fallback;
            }

            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static bool GetBool(Dictionary<string, string> map, string key, bool fallback)
        {
            if (!map.TryGetValue(key, out var s) || string.IsNullOrWhiteSpace(s))
            {
                return fallback;
            }

            if (bool.TryParse(s, out var value))
            {
                return value;
            }

            // Accept 0/1
            if (s == "0") return false;
            if (s == "1") return true;

            return fallback;
        }

        private static string GetString(Dictionary<string, string> map, string key, string fallback)
        {
            return map.TryGetValue(key, out var s) ? (s ?? fallback).Trim() : fallback;
        }
    }
}
