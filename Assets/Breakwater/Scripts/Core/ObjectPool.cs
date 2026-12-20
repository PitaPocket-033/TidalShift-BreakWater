using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight reusable object pool for Components to eliminate runtime Instantiate/Destroy churn.
/// </summary>
public class ObjectPool<T> where T : Component
{
    private readonly Stack<T> inactive = new Stack<T>();
    private readonly List<T> active = new List<T>();
    private readonly Func<T> factory;
    private readonly Transform container;
    private readonly Action<T> onGet;
    private readonly Action<T> onRelease;

    public int ActiveCount => active.Count;
    public int InactiveCount => inactive.Count;
    public IReadOnlyList<T> ActiveItems => active;

    public ObjectPool(Func<T> factory, Transform container, int prewarmCount = 0, Action<T> onGet = null, Action<T> onRelease = null)
    {
        this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        this.container = container;
        this.onGet = onGet;
        this.onRelease = onRelease;

        for (int i = 0; i < prewarmCount; i++)
        {
            T item = CreateInstance();
            item.gameObject.SetActive(false);
            inactive.Push(item);
        }
    }

    public T Get()
    {
        T item = inactive.Count > 0 ? inactive.Pop() : CreateInstance();
        if (container != null && item.transform.parent != container)
        {
            item.transform.SetParent(container, false);
        }
        item.gameObject.SetActive(true);
        active.Add(item);
        onGet?.Invoke(item);
        return item;
    }

    public void Release(T item)
    {
        if (item == null) return;
        if (!active.Remove(item)) return;
        onRelease?.Invoke(item);
        item.gameObject.SetActive(false);
        inactive.Push(item);
    }

    public void ReleaseAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            T item = active[i];
            if (item == null) continue;
            onRelease?.Invoke(item);
            item.gameObject.SetActive(false);
            inactive.Push(item);
        }
        active.Clear();
    }

    private T CreateInstance()
    {
        T item = factory();
        if (container != null)
        {
            item.transform.SetParent(container, false);
        }
        return item;
    }
}
