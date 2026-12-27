using NUnit.Framework.Internal;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

public class ObjectPool : MonoBehaviour
{
    public GameObject prefab;//要创建的预制体 
    public int initCount = 20;//初始数量

    private Queue<GameObject> poolQueue = new Queue<GameObject>();

    private void Awake()
    {
        //预先创建初始数量的预制体并存池
        for (int i = 0; i < initCount; i++)
        {
            GameObject go = CreateNew();
            poolQueue.Enqueue(go);
        }
    }

    /// <summary>
    /// 创建物体并置为失活状态
    /// </summary>
    /// <returns></returns>
    private GameObject CreateNew()
    {
        GameObject go = Instantiate(prefab, transform);
        go.SetActive(false);
        return go;
    }

    /// <summary>
    /// 取出物体
    /// </summary>
    /// <param name="pos">位置</param>
    /// <param name="rot">旋转</param>
    /// <returns></returns>
    public GameObject Get(Vector3 pos, Quaternion rot)
    {
        GameObject go;
        if (poolQueue.Count > 0)
        {
            go = poolQueue.Dequeue();//从池内取出
        }

        else
        {
            go = CreateNew();//若池子取空，动态创建新物体
        }

        //先设置位置和旋转再激活，避免OnEnable在旧位置执行导致拖尾从旧位置拉出
        go.transform.SetPositionAndRotation(pos, rot);//设置位置和旋转
        go.SetActive(true);//激活
        return go;
    }

    /// <summary>
    /// 取出物体（只设置位置，保持原有旋转）
    /// </summary>
    /// <param name="pos">位置</param>
    /// <returns></returns>
    public GameObject Get(Vector3 pos)
    {
        GameObject go;
        if (poolQueue.Count > 0)
        {
            go = poolQueue.Dequeue();
        }
        else
        {
            go = CreateNew();
        }

        //只设置位置再激活，旋转保持取出前的值
        go.transform.position = pos;
        go.SetActive(true);//激活
        return go;
    }

    /// <summary>
    /// 回收物体
    /// </summary>
    /// <param name="go"></param>
    public void Release(GameObject go)
    {
        go.SetActive(false);
        poolQueue.Enqueue(go);
    }

    /// <summary>
    /// 清空池子（切换场景时调用）
    /// </summary>
    public void ClearPool()
    {
        while (poolQueue.Count > 0)
        {
            Destroy(poolQueue.Dequeue());
        }
    }
}
