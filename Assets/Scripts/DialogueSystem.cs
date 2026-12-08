using System;
using System.Collections.Generic;
using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 对话系统：保存“正在说的话”，按 E 翻到下一句。
    /// 画面由 GameUI 负责绘制。
    /// </summary>
    public class DialogueSystem : MonoBehaviour
    {
        public static DialogueSystem Instance { get; private set; }

        public bool IsOpen => lines != null;
        public string Speaker { get; private set; }
        public string CurrentLine => IsOpen ? lines[index] : null;

        /// <summary>对话打开时、以及刚关闭的那一帧，玩家都不能动（防止按一次 E 关了又立刻重新打开）</summary>
        public bool BlocksPlayer => IsOpen || Time.frameCount == closedFrame;

        List<string> lines;
        int index;
        Action onFinished;
        int openedFrame = -1;
        int closedFrame = -1;

        void Awake() => Instance = this;

        /// <summary>开始一段对话。onFinished 会在最后一句说完后调用。</summary>
        public void Show(string speaker, IList<string> newLines, Action onFinished = null)
        {
            if (newLines == null || newLines.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }
            Speaker = speaker;
            lines = new List<string>(newLines);
            index = 0;
            this.onFinished = onFinished;
            openedFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            if (!InputHelper.InteractPressed()) return;

            index++;
            if (index >= lines.Count)
            {
                var callback = onFinished;
                lines = null;
                onFinished = null;
                closedFrame = Time.frameCount;
                callback?.Invoke();
            }
        }
    }
}
