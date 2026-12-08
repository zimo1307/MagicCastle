using System.Collections.Generic;
using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 第一版的界面，全部用代码绘制（不需要手动搭 UI）：
    /// 对话框、互动提示、任务列表、好感度、NPC 名字、弹出消息。
    /// 以后熟悉了可以换成 Unity 的 Canvas UI。
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        const float RefHeight = 720f; // 按 720p 设计，其他分辨率自动缩放

        static readonly List<(string text, float time)> toasts = new List<(string, float)>();

        Font font;
        GUIStyle label, title, small, box, center;
        Texture2D panelTex;

        /// <summary>在屏幕上方弹出一条消息，2.5 秒后消失</summary>
        public static void Toast(string text)
        {
            toasts.Add((text, Time.time));
            Debug.Log("[MagicCastle] " + text);
        }

        void OnDisable() => toasts.Clear();

        void EnsureStyles()
        {
            if (label != null) return;
            // 用 Windows 自带中文字体，保证中文正常显示
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Arial" }, 20);
            panelTex = new Texture2D(1, 1);
            panelTex.SetPixel(0, 0, new Color(0.1f, 0.07f, 0.18f, 0.88f));
            panelTex.Apply();

            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 20, wordWrap = true, richText = true };
            label.normal.textColor = Color.white;
            title = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(1f, 0.85f, 0.4f);
            small = new GUIStyle(label) { fontSize = 16 };
            small.normal.textColor = new Color(0.85f, 0.85f, 0.95f);
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            box = new GUIStyle(GUI.skin.box);
            box.normal.background = panelTex;
        }

        void OnGUI()
        {
            EnsureStyles();
            float scale = Screen.height / RefHeight;
            float w = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

            DrawNpcNames(scale);
            DrawQuestPanel();
            DrawAffectionPanel(w);
            DrawToasts(w);

            var dialogue = DialogueSystem.Instance;
            if (dialogue != null && dialogue.IsOpen)
            {
                DrawDialogue(w, dialogue);
            }
            else
            {
                var player = PlayerController.Instance;
                if (player != null && player.NearestInteractable != null)
                    Panel(new Rect(w / 2 - 180, RefHeight - 80, 360, 44), player.NearestInteractable.Prompt, center);
                GUI.Label(new Rect(12, RefHeight - 32, 600, 28), "WASD / 方向键 移动    E / 空格 互动", small);
            }
        }

        void DrawDialogue(float w, DialogueSystem d)
        {
            var r = new Rect(40, RefHeight - 200, w - 80, 170);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 20, r.y + 12, r.width - 40, 30), d.Speaker, title);
            GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 90), d.CurrentLine, label);
            GUI.Label(new Rect(r.xMax - 180, r.yMax - 34, 170, 28), "▼ 按 E 继续", small);
        }

        void DrawQuestPanel()
        {
            var qm = QuestManager.Instance;
            if (qm == null) return;
            var sb = new System.Text.StringBuilder();
            if (qm.ActiveQuests.Count == 0) sb.Append("（暂无任务，和城堡里的人聊聊吧）");
            foreach (var q in qm.ActiveQuests)
            {
                int have = Mathf.Min(qm.GetItemCount(q.itemId), q.requiredCount);
                string status = have >= q.requiredCount ? "<color=#7CFC9A>可交付</color>" : $"{have}/{q.requiredCount}";
                sb.Append($"· {q.title}  [{status}]\n  <size=15>{q.description}</size>\n");
            }
            string text = sb.ToString().TrimEnd();
            float h = label.CalcHeight(new GUIContent(text), 340) + 56;
            var r = new Rect(12, 12, 370, h);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 14, r.y + 8, 340, 30), "任务", title);
            GUI.Label(new Rect(r.x + 14, r.y + 42, 340, h - 46), text, label);
        }

        void DrawAffectionPanel(float w)
        {
            var am = AffectionManager.Instance;
            if (am == null || NPC.All.Count == 0) return;
            float h = 50 + NPC.All.Count * 30;
            var r = new Rect(w - 312, 12, 300, h);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 14, r.y + 8, 270, 30), "好感度", title);
            for (int i = 0; i < NPC.All.Count; i++)
            {
                var npc = NPC.All[i];
                int v = am.Get(npc.npcId);
                GUI.Label(new Rect(r.x + 14, r.y + 44 + i * 30, 280, 28),
                    $"{npc.displayName}  <color=#FF8FB8>{AffectionManager.GetStars(v)}</color>  <size=15>{AffectionManager.GetLevelName(v)} {v}</size>", label);
            }
        }

        void DrawNpcNames(float scale)
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var npc in NPC.All)
            {
                Vector3 sp = cam.WorldToScreenPoint(npc.transform.position + Vector3.up * 0.9f);
                if (sp.z < 0) continue;
                float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
                GUI.Label(new Rect(x - 80, y - 14, 160, 28), npc.displayName, center);
            }
        }

        void DrawToasts(float w)
        {
            toasts.RemoveAll(t => Time.time - t.time > 2.5f);
            for (int i = 0; i < toasts.Count; i++)
                Panel(new Rect(w / 2 - 230, 16 + i * 46, 460, 40), toasts[i].text, center);
        }

        void Panel(Rect r, string text, GUIStyle style)
        {
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(r, text, style);
        }
    }
}
