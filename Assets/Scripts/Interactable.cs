using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 所有“可以按 E 互动”的东西都继承这个类（比如 NPC）。
    /// 以后想加告示牌、宝箱，也可以继承它。
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>靠近时屏幕下方显示的提示文字</summary>
        public abstract string Prompt { get; }

        /// <summary>玩家按下互动键时调用</summary>
        public abstract void Interact(PlayerController player);
    }
}
