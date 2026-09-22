using UnityEngine;
using UnityEngine.Events;
using System;
namespace TheVayuputra.Core
{
   using UnityEngine;
using UnityEngine.Events;
using System;

public class OrientationManager : MonoBehaviour
{
    private static OrientationManager _instance;
    public static OrientationManager Instance
    {
        get
        {
            if (_instance == null)
                CreateInstance();
            return _instance;
        }
    }
    public event Action<bool> OnOrientationChanged;
    public bool IsPortrait { get; private set; }

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize once
        RefreshOrientation();
    }
    public void RefreshOrientation()
    {
        bool newIsPortrait = Screen.height > Screen.width;

        if (newIsPortrait == IsPortrait)
            return;

        IsPortrait = newIsPortrait;
        FireEvents();
    }

    void FireEvents()
    {
        OnOrientationChanged?.Invoke(IsPortrait);
    }

    static void CreateInstance()
    {
        GameObject go = new GameObject("[OrientationManager]");
        _instance = go.AddComponent<OrientationManager>();
    }
}

}
