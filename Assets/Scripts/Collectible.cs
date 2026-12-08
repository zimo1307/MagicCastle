using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 可拾取的任务物品（魔法水晶、汤勺……）。玩家走上去自动拾取。
    /// 需要一个勾选了 Is Trigger 的 Collider2D。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        public string itemId = "crystal";
        public string itemName = "魔法水晶";

        [Tooltip("勾选后，只有接了需要它的任务才能拾取")]
        public bool requireActiveQuest = true;

        [Tooltip("上下漂浮的幅度")]
        public float bobAmplitude = 0.12f;

        Vector3 startPos;
        float lastHintTime = -9999f;

        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void Start() => startPos = transform.position;

        void Update()
        {
            transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * 3f) * bobAmplitude;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var qm = QuestManager.Instance;
            if (qm == null) return;

            if (requireActiveQuest && !qm.IsItemWanted(itemId))
            {
                if (Time.time - lastHintTime > 3f)
                {
                    lastHintTime = Time.time;
                    GameUI.Toast($"一个闪闪发光的{itemName}……也许有人正需要它。");
                }
                return;
            }

            qm.AddItem(itemId, itemName, 1);
            Destroy(gameObject);
        }
    }
}
