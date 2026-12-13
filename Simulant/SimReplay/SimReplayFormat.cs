using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Simulant.SimReplay
{
    // 繁中服分支新增（模擬重播）：重播檔（.simrec）的基本格式。
    // 一行一筆，欄位以 Tab 分隔，第一欄是種類；文字欄位跳脫 \、Tab、CR、LF，所以一筆資料永遠只佔一行。
    // 這裡和 Simulant/Replay（讀遊戲本身的副本錄影檔 FFXIVREPLAY）無關。

    /// <summary>重播檔的跳脫、數字格式與切行。只依賴 BCL，可以直接在單元測試裡編譯。</summary>
    internal static class SimReplayFormat
    {
        internal const string Magic = "SIMREC";
        /// <summary>格式版本。改了行的格式或段落亂數的導出方式（SegmentSeeds.Derive）就要加一。</summary>
        internal const int Version = 1;

        internal static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            if (text.IndexOfAny(new[] { '\\', '\t', '\r', '\n' }) < 0)
                return text;

            var builder = new StringBuilder(text.Length + 8);
            foreach (var c in text)
            {
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '\t': builder.Append("\\t"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\n': builder.Append("\\n"); break;
                    default: builder.Append(c); break;
                }
            }

            return builder.ToString();
        }

        internal static string Unescape(string field)
        {
            if (string.IsNullOrEmpty(field) || field.IndexOf('\\') < 0)
                return field ?? string.Empty;

            var builder = new StringBuilder(field.Length);
            for (var i = 0; i < field.Length; i++)
            {
                var c = field[i];
                if (c != '\\' || i + 1 >= field.Length)
                {
                    builder.Append(c);
                    continue;
                }

                var next = field[++i];
                switch (next)
                {
                    case 't': builder.Append('\t'); break;
                    case 'r': builder.Append('\r'); break;
                    case 'n': builder.Append('\n'); break;
                    default: builder.Append(next); break;
                }
            }

            return builder.ToString();
        }

        /// <summary>座標、面向、秒數：InvariantCulture，最多 4 位小數。</summary>
        internal static string Num(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

        internal static string Int(long value) => value.ToString(CultureInfo.InvariantCulture);

        internal static string Join(string kind, params string[] fields)
        {
            var builder = new StringBuilder(64);
            builder.Append(Escape(kind));
            foreach (var field in fields)
                builder.Append('\t').Append(Escape(field));
            return builder.ToString();
        }

        internal static string[] Split(string line)
        {
            var parts = (line ?? string.Empty).Split('\t');
            for (var i = 0; i < parts.Length; i++)
                parts[i] = Unescape(parts[i]);
            return parts;
        }

        internal static double ParseNum(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        internal static float ParseFloat(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        internal static int ParseInt(string text) => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        internal static long ParseLong(string text) => long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        internal static uint ParseUInt(string text) => uint.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        internal static ushort ParseUShort(string text) => ushort.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        internal static byte ParseByte(string text) => byte.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);

        internal static string Group(params string[] values) => string.Join(",", values);

        internal static IEnumerable<string> SplitList(string text, char separator)
            => string.IsNullOrEmpty(text) ? Array.Empty<string>() : text.Split(separator);
    }

    /// <summary>一個角色在某一刻的狀態。Flag 對隊員是「存活」，對敵人是「可以選中」。</summary>
    internal struct ActorSample
    {
        internal ActorSample(float x, float y, float z, float heading, uint hp, uint maxHp, bool flag)
        {
            X = x;
            Y = y;
            Z = z;
            Heading = heading;
            Hp = hp;
            MaxHp = maxHp;
            Flag = flag;
        }

        internal float X, Y, Z, Heading;
        internal uint Hp, MaxHp;
        internal bool Flag;
    }

    /// <summary>狀態除了編號、秒數、參數之外的效果：護盾量、受傷時消失、持續回復或傷害、定身、明確的到期時間。</summary>
    internal struct StatusDetail
    {
        internal StatusDetail(uint value, bool breaksOnDamage, uint periodicAmount, bool periodicHealing,
            double tickInterval, bool lockMovement, double? expiresAt)
        {
            Value = value;
            BreaksOnDamage = breaksOnDamage;
            PeriodicAmount = periodicAmount;
            PeriodicHealing = periodicHealing;
            TickInterval = tickInterval;
            LockMovement = lockMovement;
            ExpiresAt = expiresAt;
        }

        internal readonly uint Value;
        internal readonly bool BreaksOnDamage;
        internal readonly uint PeriodicAmount;
        internal readonly bool PeriodicHealing;
        internal readonly double TickInterval;
        internal readonly bool LockMovement;
        /// <summary>排程秒數；null 表示依持續時間計算。</summary>
        internal readonly double? ExpiresAt;
    }

    /// <summary>技能對單一目標的一個效果，欄位和遊戲的 ActionEffect 相同。</summary>
    internal struct EffectSample : IEquatable<EffectSample>
    {
        internal EffectSample(byte type, byte p0, byte p1, byte p2, byte p3, byte p4, ushort value)
        {
            Type = type;
            P0 = p0;
            P1 = p1;
            P2 = p2;
            P3 = p3;
            P4 = p4;
            Value = value;
        }

        internal byte Type, P0, P1, P2, P3, P4;
        internal ushort Value;

        public bool Equals(EffectSample other)
            => Type == other.Type && P0 == other.P0 && P1 == other.P1 && P2 == other.P2 &&
               P3 == other.P3 && P4 == other.P4 && Value == other.Value;

        public override bool Equals(object obj) => obj is EffectSample other && Equals(other);

        public override int GetHashCode() => (Type << 24) ^ (P0 << 16) ^ (P1 << 8) ^ P2 ^ (P3 << 20) ^ (P4 << 12) ^ (Value << 4);

        public override string ToString() => $"{Type}.{P0}.{P1}.{P2}.{P3}.{P4}.{Value}";
    }
}
