using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicCastle
{
    public enum QuestState { NotStarted, Active, Completed }

    /// <summary>
    /// 一个“收集物品”类任务的数据。在 NPC 的 Inspector 里填写。
    /// </summary>
    [Serializable]
    public class QuestData
    {
        [Tooltip("任务唯一编号，留空表示这个 NPC 没有任务")]
        public string id;
        public string title;
        [TextArea] public string description;
        [Tooltip("需要收集的物品编号，要和 Collectible 的 itemId 一致")]
        public string itemId;
        public string itemName;
        public int requiredCount = 1;
        [Tooltip("完成后增加的好感度")]
        public int rewardAffection = 20;

        public bool IsValid => !string.IsNullOrEmpty(id);
    }

    /// <summary>
    /// 任务管理：记录任务状态和背包里的物品数量。
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        readonly Dictionary<string, QuestState> states = new Dictionary<string, QuestState>();
        readonly List<QuestData> activeQuests = new List<QuestData>();
        readonly Dictionary<string, int> inventory = new Dictionary<string, int>();

        public IReadOnlyList<QuestData> ActiveQuests => activeQuests;

        void Awake() => Instance = this;

        public QuestState GetState(QuestData q) =>
            states.TryGetValue(q.id, out var s) ? s : QuestState.NotStarted;

        public void StartQuest(QuestData q)
        {
            if (GetState(q) != QuestState.NotStarted) return;
            states[q.id] = QuestState.Active;
            activeQuests.Add(q);
            GameUI.Toast($"接受任务：{q.title}");
        }

        public int GetItemCount(string itemId) => inventory.TryGetValue(itemId, out var n) ? n : 0;

        /// <summary>有没有进行中的任务需要这个物品</summary>
        public bool IsItemWanted(string itemId)
        {
            foreach (var q in activeQuests)
                if (q.itemId == itemId && GetItemCount(itemId) < q.requiredCount) return true;
            return false;
        }

        public void AddItem(string itemId, string itemName, int amount = 1)
        {
            inventory[itemId] = GetItemCount(itemId) + amount;
            GameUI.Toast($"获得 {itemName} ×{amount}（共 {GetItemCount(itemId)}）");
        }

        public bool IsReadyToComplete(QuestData q) =>
            GetState(q) == QuestState.Active && GetItemCount(q.itemId) >= q.requiredCount;

        public void Complete(QuestData q)
        {
            if (!IsReadyToComplete(q)) return;
            inventory[q.itemId] = GetItemCount(q.itemId) - q.requiredCount;
            states[q.id] = QuestState.Completed;
            activeQuests.Remove(q);
            GameUI.Toast($"任务完成：{q.title}");
        }
    }
}
