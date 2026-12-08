using System.Collections.Generic;
using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// NPC：可以对话、可以发布一个收集任务、有好感度。
    /// 所有文字都可以在 Inspector 里直接修改。
    /// </summary>
    public class NPC : Interactable
    {
        public static readonly List<NPC> All = new List<NPC>();

        [Header("基本信息")]
        [Tooltip("内部编号，每个 NPC 要不一样")]
        public string npcId = "npc";
        public string displayName = "NPC";

        [Header("日常对话")]
        [TextArea] public string[] strangerLines = { "你好。" };
        [Tooltip("好感度达到这个值后，改说 friendLines")]
        public int friendThreshold = 40;
        [TextArea] public string[] friendLines = { "又见面了，朋友！" };

        [Header("好感度")]
        [Tooltip("每次聊天增加的好感度")]
        public int talkAffection = 3;
        [Tooltip("聊天加好感的冷却时间（秒），防止一直按 E 刷好感")]
        public float talkCooldown = 30f;

        [Header("任务（id 留空表示没有任务）")]
        public QuestData quest = new QuestData();
        [TextArea] public string[] questOfferLines;
        [TextArea] public string[] questInProgressLines;
        [TextArea] public string[] questCompleteLines;

        float lastTalkTime = -9999f;

        public override string Prompt => $"按 E 与 {displayName} 交谈";

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public override void Interact(PlayerController player)
        {
            var qm = QuestManager.Instance;
            if (qm != null && quest != null && quest.IsValid)
            {
                switch (qm.GetState(quest))
                {
                    case QuestState.NotStarted:
                        Say(questOfferLines, () => qm.StartQuest(quest));
                        return;

                    case QuestState.Active:
                        if (qm.IsReadyToComplete(quest))
                        {
                            Say(questCompleteLines, () =>
                            {
                                qm.Complete(quest);
                                AddAffection(quest.rewardAffection);
                            });
                        }
                        else
                        {
                            var lines = new List<string>(questInProgressLines ?? new string[0])
                            {
                                $"（{quest.itemName}：{qm.GetItemCount(quest.itemId)} / {quest.requiredCount}）"
                            };
                            Say(lines, null);
                        }
                        return;
                }
            }

            // 没有任务或任务已完成：日常聊天
            int affection = AffectionManager.Instance != null ? AffectionManager.Instance.Get(npcId) : 0;
            bool isFriend = affection >= friendThreshold && friendLines != null && friendLines.Length > 0;
            Say(isFriend ? friendLines : strangerLines, () =>
            {
                if (Time.time - lastTalkTime >= talkCooldown)
                {
                    lastTalkTime = Time.time;
                    AddAffection(talkAffection);
                }
            });
        }

        void Say(IList<string> lines, System.Action onFinished)
        {
            if (DialogueSystem.Instance != null)
                DialogueSystem.Instance.Show(displayName, lines, onFinished);
            else
                onFinished?.Invoke();
        }

        void AddAffection(int amount)
        {
            if (AffectionManager.Instance != null)
                AffectionManager.Instance.Add(npcId, displayName, amount);
        }
    }
}
