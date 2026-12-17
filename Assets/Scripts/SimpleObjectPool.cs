using UnityEngine;
namespace Torchlight
{
    public class SimpleObjectPool<T> where T : Component
    {
        public readonly T[] items;
        public SimpleObjectPool(int count, string name)
        {
            var root = new GameObject(name).transform;
            items = new T[count];
            for (int i = 0; i < count; i++)
            {
                var obj = new GameObject(typeof(T).Name);
                obj.transform.SetParent(root);
                obj.SetActive(false);
                items[i] = obj.AddComponent<T>();
                obj.AddComponent<SpriteRenderer>().sortingLayerName = "Units";
            }
        }
        public T Take()
        {
            foreach (var item in items) if (!item.gameObject.activeSelf)
                {
                    item.gameObject.SetActive(true);
                    return item;
                }
            return null;
        }
        public void Clear() { foreach (var item in items) item.gameObject.SetActive(false); }
    }
}
