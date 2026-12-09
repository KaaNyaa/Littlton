using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Generic reference-type object pool with lifecycle callbacks, active-instance tracking,
/// and a configurable maximum retained size.
/// </summary>
/// <typeparam name="T">Reference type stored and recycled by the pool</typeparam>
public sealed class ObjectPool<T> where T : class
{
    private readonly Func<T> _createFunc;
    private readonly Action<T> _onGet;
    private readonly Action<T> _onRelease;
    private readonly Action<T> _onDestroy;
    private readonly int _maxSize;
    private readonly Stack<T> _pool;
    private readonly HashSet<T> _activeSet;

    /// <summary>
    /// Number of instances currently waiting in the inactive pool stack.
    /// </summary>
    public int CountInactive => _pool.Count;

    /// <summary>
    /// Number of instances currently checked out and tracked as active.
    /// </summary>
    public int CountActive => _activeSet.Count;

    /// <summary>
    /// Total number of pooled instances across both inactive and active states.
    /// </summary>
    public int CountAll => CountInactive + CountActive;

    /// <summary>
    /// Initializes a new ObjectPool and pre-warms up to initialCapacity instances.
	/// </summary>
	/// <param name="createFunc">Factory delegate used to allocate new instances when needed.</param>
	/// <param name="onGet">Optional callback invoked when an instance is retrieved.</param>
	/// <param name="onRelease">Optional callback invoked when an active instance is returned.</param>
	/// <param name="onDestroy">Optional callback invoked when excess or cleared instances are discarded.</param>
	/// <param name="initialCapacity">Number of instances to pre-allocate at construction.</param>
	/// <param name="maxSize">Maximum number of inactive instances retained in the pool (minimum 1).</param>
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

        // Pre-populate inactive instances up to maxSize to reduce runtime allocation spikes.
        for (int i = 0; i < initialCapacity; i++)
        {
            T item = _createFunc();
            if (item != null && _pool.Count < _maxSize)
            {
                _pool.Push(item);
            }
        }
    }

    /// <summary>
    /// Retrieves an instance from the inactive pool or creates a new one, marks it active,
	/// and runs the onGet callback.
    /// </summary>
    /// <returns>An active instance, or null if createFunc returns null</returns>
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

    /// <summary>
    /// Returns an active instance to the pool, or destroys it if the pool has reached maxSize.
	/// Ignores null or non-active items.
    /// </summary>
    /// <param name="item">Instance being returned to the pool</param>
    public void Release(T item)
    {
        if (item == null)
        {
            return;
        }

        // Guard against double-releases or returning items not tracked as active.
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

    /// <summary>
    /// Invokes onDestroy for all pooled inactive items and clears both inactive and active tracking.
    /// </summary>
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

/// <summary>
/// Specialized Unity Component pool wrapping ObjectPool&lt;T&gt; to handle instantiation,
/// active/inactive GameObject state toggling, parent hierarchy assignment, and destruction.
/// </summary>
/// <typeparam name="T">Unity Component type instantiated from the source prefab.</typeparam>
public sealed class ComponentPool<T> where T : Component
{
    private readonly ObjectPool<T> _innerPool;
    private readonly T _prefab;
    private readonly Transform _activeParent;
    private readonly Transform _inactiveParent;

    /// <summary>
    /// Number of pooled component instances currently inactive.
    /// </summary>
    public int CountInactive => _innerPool.CountInactive;

    /// <summary>
    /// Number of pooled component instances currently checked out as active.
    /// </summary>
    public int CountActive => _innerPool.CountActive;

    /// <summary>
    /// Initializes a ComponentPool from a prefab with optional active/inactive hierarchy parents.
	/// </summary>
	/// <param name="prefab">Source component prefab to instantiate.</param>
	/// <param name="activeParent">Optional parent transform assigned when retrieving an instance.</param>
	/// <param name="inactiveParent">Optional parent transform assigned when creating or releasing an instance.</param>
	/// <param name="initialCapacity">Number of instances to pre-allocate at construction.</param>
	/// <param name="maxSize">Maximum number of inactive instances retained in the pool.</param>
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

    /// <summary>
    /// Instantiates a new inactive copy of the prefab under the inactive parent.
    /// </summary>
    private T CreateInstance()
    {
        T instance = UnityEngine.Object.Instantiate(_prefab, _inactiveParent);
        instance.gameObject.SetActive(false);
        return instance;
    }

    /// <summary>
    /// Moves the component under the active parent if configured and activates its GameObject.
    /// </summary>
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

    /// <summary>
    /// Deactivates the component's GameObject and returns it under the inactive parent if configured.
    /// </summary>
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

    /// <summary>
    /// Destroys the underlying GameObject when an instance is evicted or cleared from the pool.
    /// </summary>
    private void HandleDestroy(T instance)
    {
        if (instance != null)
        {
            UnityEngine.Object.Destroy(instance.gameObject);
        }
    }

    /// <summary>
    /// Retrieves and activates a component instance from the pool.
    /// </summary>
    public T Get()
    {
        return _innerPool.Get();
    }

    /// <summary>
    /// Deactivates and returns a component instance to the pool.
    /// </summary>
    public void Release(T instance)
    {
        _innerPool.Release(instance);
    }

    /// <summary>
    /// Clears the underlying pool and destroys pooled GameObjects.
    /// </summary>
    public void Clear()
    {
        _innerPool.Clear();
    }
}