using Assets.Scripts.Core.Data;
using UnityEngine;

namespace Assets.Scripts.Skills.Woodcutting
{
    [CreateAssetMenu(fileName = "TreeDatabase", menuName = "Assets/Databases/Tree Database")]
    public sealed class TreeDatabase : Database<TreeData>
    {
#if UNITY_EDITOR
        [ContextMenu("Find All In Project")]
        private void FindAllInProjectMenu() => FindAllInProject();
#endif
    }
}