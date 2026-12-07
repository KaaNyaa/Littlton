using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class ObjectPool<T> where T : class
{
    private readonly Func<T> _createFunc;
    private readonly Action<T> _onGet;
    private readonly Action<T> _onRelease;
    private readonly Action<T> _onDestroy;
    private readonly int _maxSize;
    private readonly Stack<T> _pool;
    private readonly HashSet<T> _activeSet;

    public int CountInactive => _pool.Count;
    public int CountActive => _activeSet.Count;
    public int CountAll => CountInactive + CountActive;

    public ObjectPool(
        Func<T> createFunc,
        Action<T> onGet = null,
        Action<T> onRelease = null,
        Action<T> onDestroy = null,
        int initialCapacity = 16,
        int maxSize = 256)
    {
        _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
        _onGet = onGet;
        _onRelease = onRelease;
        _onDestroy = onDestroy;
        _maxSize = Math.Max(1, maxSize);
        _pool = new Stack<T>(Math.Max(0, initialCapacity));
        _activeSet = new HashSet<T>();

        for (int i = 0; i < initialCapacity; i++)
        {
            T item = _createFunc();
            if (item != null && _pool.Count < _maxSize)
            {
                _pool.Push(item);
            }
        }
    }

    public T Get()
    {
        T item = _pool.Count > 0 ? _pool.Pop() : _createFunc();
        if (item == null)
        {
            return null;
        }

        _activeSet.Add(item);
        _onGet?.Invoke(item);
        return item;
    }

    public void Release(T item)
    {
        if (item == null)
        {
            return;
        }

        if (!_activeSet.Remove(item))
        {
            return;
        }

        _onRelease?.Invoke(item);

        if (_pool.Count < _maxSize)
        {
            _pool.Push(item);
        }
        else
        {
            _onDestroy?.Invoke(item);
        }
    }

    public void Clear()
    {
        if (_onDestroy != null)
        {
            foreach (T item in _pool)
            {
                _onDestroy(item);
            }
        }

        _pool.Clear();
        _activeSet.Clear();
    }
}

public sealed class ComponentPool<T> where T : Component
{
    private readonly ObjectPool<T> _innerPool;
    private readonly T _prefab;
    private readonly Transform _activeParent;
    private readonly Transform _inactiveParent;

    public int CountInactive => _innerPool.CountInactive;
    public int CountActive => _innerPool.CountActive;

    public ComponentPool(
        T prefab,
        Transform activeParent = null,
        Transform inactiveParent = null,
        int initialCapacity = 16,
        int maxSize = 256)
    {
        if (prefab == null)
        {
            throw new ArgumentNullException(nameof(prefab));
        }

        _prefab = prefab;
        _activeParent = activeParent;
        _inactiveParent = inactiveParent;

        _innerPool = new ObjectPool<T>(
            createFunc: CreateInstance,
            onGet: HandleGet,
            onRelease: HandleRelease,
            onDestroy: HandleDestroy,
            initialCapacity: initialCapacity,
            maxSize: maxSize);
    }

    private T CreateInstance()
    {
        T instance = UnityEngine.Object.Instantiate(_prefab, _inactiveParent);
        instance.gameObject.SetActive(false);
        return instance;
    }

    private void HandleGet(T instance)
    {
        if (instance == null)
        {
            return;
        }

        if (_activeParent != null)
        {
            instance.transform.SetParent(_activeParent, false);
        }

        instance.gameObject.SetActive(true);
    }

    private void HandleRelease(T instance)
    {
        if (instance == null)
        {
            return;
        }

        instance.gameObject.SetActive(false);

        if (_inactiveParent != null)
        {
            instance.transform.SetParent(_inactiveParent, false);
        }
    }

    private void HandleDestroy(T instance)
    {
        if (instance != null)
        {
            UnityEngine.Object.Destroy(instance.gameObject);
        }
    }

    public T Get()
    {
        return _innerPool.Get();
    }

    public void Release(T instance)
    {
        _innerPool.Release(instance);
    }

    public void Clear()
    {
        _innerPool.Clear();
    }
}