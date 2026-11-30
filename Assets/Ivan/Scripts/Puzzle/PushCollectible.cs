using UnityEngine;

namespace Ivan.Puzzle
{
    // 可被「接收器」识别的推动物标记。
    // 只是给物体挂一个分类，本身不影响物理；配合 PushCollector 使用。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Pushable Collectible")]
    public class PushCollectible : MonoBehaviour
    {
        [Tooltip("分类名，要和接收器上填的一致，例如 Nut / Eye")]
        [SerializeField] private string m_kind = "Default";

        public string Kind => m_kind;
    }
}
