using UnityEngine;
using System.Collections.Generic;

public class AnimationPoolManager : MonoBehaviour
{
    private static AnimationPoolManager instance;
    public static AnimationPoolManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AnimationPoolManager>();
                if (instance == null)
                {
                    GameObject obj = new GameObject("AnimationPoolManager");
                    instance = obj.AddComponent<AnimationPoolManager>();
                    DontDestroyOnLoad(obj);
                }
            }
            return instance;
        }
    }
    
    private Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    public GameObject GetPooledObject(GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Cannot pool null prefab!");
            return null;
        }
        
        if (!pools.ContainsKey(prefab))
        {
            pools[prefab] = new Queue<GameObject>();
        }
        
        if (pools[prefab].Count > 0)
        {
            var obj = pools[prefab].Dequeue();
            obj.SetActive(true);
            return obj;
        }
        
        return Instantiate(prefab);
    }
    
    public void ReturnToPool(GameObject prefab, GameObject instance)
    {
        if (prefab == null || instance == null)
        {
            Debug.LogWarning("Cannot return null prefab or instance to pool!");
            return;
        }
        
        instance.SetActive(false);
        instance.transform.SetParent(transform); // Organize under pool manager
        
        if (!pools.ContainsKey(prefab))
        {
            pools[prefab] = new Queue<GameObject>();
        }
        
        pools[prefab].Enqueue(instance);
    }
}