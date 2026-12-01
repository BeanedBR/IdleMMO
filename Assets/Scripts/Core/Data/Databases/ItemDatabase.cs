using Assets.Scripts.Core.Data;
using UnityEngine;

namespace Assets.Data.Items
{
    [CreateAssetMenu(fileName = "ItemDatabase", menuName = "Assets/Databases/Item Database")]
    public sealed class ItemDatabase : Database<ItemData>
    {
#if UNITY_EDITOR
        [ContextMenu("Find All In Project")]
        private void FindAllInProjectMenu() => FindAllInProject();
#endif
    }
}