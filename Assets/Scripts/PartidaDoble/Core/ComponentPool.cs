using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Patrón Object Pool: reutiliza objetos que aparecen repetidamente (letreros de
    /// retroalimentación, notificaciones) en lugar de crearlos y destruirlos.
    /// </summary>
    public class ComponentPool<T> where T : Component
    {
        private readonly T template;
        private readonly Transform parent;
        private readonly Stack<T> free = new Stack<T>();

        public ComponentPool(T template, Transform parent, int prewarm = 0)
        {
            this.template = template;
            this.parent = parent;
            template.gameObject.SetActive(false);
            for (int i = 0; i < prewarm; i++) free.Push(Create());
        }

        private T Create()
        {
            var item = Object.Instantiate(template, parent);
            item.gameObject.SetActive(false);
            return item;
        }

        public T Get()
        {
            var item = free.Count > 0 ? free.Pop() : Create();
            item.transform.SetAsLastSibling();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            free.Push(item);
        }
    }
}
