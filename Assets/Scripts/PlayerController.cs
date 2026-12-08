using UnityEngine;

namespace MagicCastle
{
    /// <summary>
    /// 玩家：上下左右移动，并寻找身边最近的可互动对象。
    /// 需要 Rigidbody2D（物理）和一个 Collider2D（碰撞体）。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("移动")]
        [Tooltip("每秒移动多少格")]
        public float moveSpeed = 4f;

        [Header("互动")]
        [Tooltip("离 NPC 多近才能对话")]
        public float interactRadius = 1.3f;

        public Interactable NearestInteractable { get; private set; }

        Rigidbody2D rb;
        SpriteRenderer sr;
        Vector2 input;

        void Awake()
        {
            Instance = this;
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;          // 俯视角游戏不需要重力
            rb.freezeRotation = true;      // 撞墙时不要转圈
            sr = GetComponentInChildren<SpriteRenderer>();
        }

        bool CanControl => DialogueSystem.Instance == null || !DialogueSystem.Instance.BlocksPlayer;

        void Update()
        {
            if (!CanControl)
            {
                input = Vector2.zero;
                NearestInteractable = null;
                return;
            }

            input = InputHelper.GetMove();
            if (sr != null && input.x != 0) sr.flipX = input.x < 0;

            NearestInteractable = FindNearestInteractable();
            if (NearestInteractable != null && InputHelper.InteractPressed())
                NearestInteractable.Interact(this);
        }

        void FixedUpdate()
        {
            Vector2 velocity = input * moveSpeed;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        Interactable FindNearestInteractable()
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, interactRadius))
            {
                var it = hit.GetComponentInParent<Interactable>();
                if (it == null || !it.isActiveAndEnabled) continue;
                float d = Vector2.Distance(transform.position, it.transform.position);
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }

        // 在 Scene 视图里选中玩家时，画出互动范围
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
