using System.Collections.Generic;
using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 好感度：每个 NPC 一个 0~100 的数值。
    /// 等级：0 陌生人 / 20 熟人 / 50 好友 / 80 挚友。
    /// </summary>
    public class AffectionManager : MonoBehaviour
    {
        public static AffectionManager Instance { get; private set; }
        public const int Max = 100;

        readonly Dictionary<string, int> values = new Dictionary<string, int>();

        void Awake() => Instance = this;

        public int Get(string npcId) => values.TryGetValue(npcId, out var v) ? v : 0;

        public void Add(string npcId, string displayName, int amount)
        {
            int before = Get(npcId);
            int after = Mathf.Clamp(before + amount, 0, Max);
            values[npcId] = after;
            if (after == before) return;

            string sign = amount > 0 ? "+" : "";
            GameUI.Toast($"{displayName} 好感度 {sign}{after - before}");
            if (GetLevelName(after) != GetLevelName(before))
                GameUI.Toast($"你和 {displayName} 的关系变成了「{GetLevelName(after)}」！");
        }

        public static string GetLevelName(int value)
        {
            if (value >= 80) return "挚友";
            if (value >= 50) return "好友";
            if (value >= 20) return "熟人";
            return "陌生人";
        }

        /// <summary>用 5 颗星表示好感度，例如 ★★☆☆☆</summary>
        public static string GetStars(int value)
        {
            int filled = Mathf.Clamp(value / 20, 0, 5);
            return new string('★', filled) + new string('☆', 5 - filled);
        }
    }
}
