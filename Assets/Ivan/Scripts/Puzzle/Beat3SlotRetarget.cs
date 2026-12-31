using UnityEngine;

namespace Ivan.Puzzle
{
    // Beat_3 Fox 1 专用：把 Beat3Puzzle 运行时生成的两个判断区，
    // 从 Canvas 解释文字的位置挪到场景里的「高」「低」两个物体上。
    //
    // 将目标交给谜题，用于正确匹配后的吸入动画。
    // 用法：挂在场景里已经挂了 Beat3Puzzle 的那个物体上，
    // 把「高」「低」两个物体拖到下面的字段里即可。
    public class Beat3SlotRetarget : MonoBehaviour
    {
        // 判断区由 Beat3Puzzle 在运行时创建并命名，只能按名字取。
        // 这是本组件唯一依赖原脚本内部命名的地方
        private const string k_whiteSlotName = "Beat 3 Slot 白";
        private const string k_blackSlotName = "Beat 3 Slot 黑";

        [Header("目标点（拖场景里的物体进来）")]
        [Tooltip("白字牌的判断区要挪到这里（谜面里的「高」）")]
        [SerializeField] private Transform m_whiteTarget;
        [Tooltip("黑字牌的判断区要挪到这里（谜面里的「低」）")]
        [SerializeField] private Transform m_blackTarget;

        [Tooltip("判断区沿 Z 相对目标物体的偏移（米）。贴不准时在这里微调")]
        [SerializeField] private float m_zOffset = 0f;

        private const float k_groundHeight = 0f;   // 卷轴地面高度，字牌刚体就锁在这一层

        internal Transform WhiteTarget => m_whiteTarget;
        internal Transform BlackTarget => m_blackTarget;
        internal bool Ready => m_applied;
        private bool m_applied;

        private void Update()
        {
            if (m_applied) return;

            if (m_whiteTarget == null || m_blackTarget == null)
            {
                Debug.LogWarning("[Beat3SlotRetarget] 没有指定「高」「低」目标点，判断区保持原位。", this);
                m_applied = true;
                return;
            }

            // 判断区是 Beat3Puzzle 在 Start 里才创建的，没找到就等下一帧
            Transform whiteSlot = FindSlot(k_whiteSlotName);
            Transform blackSlot = FindSlot(k_blackSlotName);
            if (whiteSlot == null || blackSlot == null) return;

            Move(whiteSlot, m_whiteTarget.position);
            Move(blackSlot, m_blackTarget.position);
            m_applied = true;

            Debug.Log($"[Beat3SlotRetarget] 判断区已挪到「{m_whiteTarget.name}」{whiteSlot.position}、" +
                      $"「{m_blackTarget.name}」{blackSlot.position}。", this);
        }

        private void Move(Transform slot, Vector3 target)
        {
            slot.position = new Vector3(target.x, k_groundHeight, target.z + m_zOffset);
        }

        private Transform FindSlot(string name)
        {
            foreach(var t in transform.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
    }
}
