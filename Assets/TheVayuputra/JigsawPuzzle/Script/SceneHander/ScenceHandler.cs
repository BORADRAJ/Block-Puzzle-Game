using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenceHandler : MonoBehaviour
{
    public static ScenceHandler Instance;
    [SerializeField] private GameObject LoadingObject;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadScene(SceneName sceneName)
    {
        //UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName.ToString());
        StartCoroutine(LoadSceneAsync(sceneName));
    }

    AsyncOperation asyncOperation;

    public IEnumerator LoadSceneAsync(SceneName sceneName)
    {
        asyncOperation = SceneManager.LoadSceneAsync(LoadSceneIndex(sceneName));
        asyncOperation.allowSceneActivation = false;
        if (asyncOperation == null)
        {
            Debug.LogError("Unable to load scene " + sceneName.ToString());
            yield return null;
        }
        while (asyncOperation.progress < 0.9f)
        {
            yield return null;
        }
        asyncOperation.allowSceneActivation = true;
        while (!asyncOperation.isDone)
        {
            yield return null;
        }

            LoadAnimationEnd();
        if (asyncOperation.isDone)
        {
            Debug.LogError("Scene " + sceneName.ToString() + " is already loaded.");
            yield return null;
        }

    }

    public int LoadSceneIndex(SceneName sceneName)
    {
        switch (sceneName)
        {
            case SceneName.MainMenu:
                LoadAnimationStart();
                return 0;
            case SceneName.GamePlay:
                LoadAnimationStart();
                return 1;
            case SceneName.LevelSelect:
                LoadAnimationStart();
                return 2;
            case SceneName.LevelComplete:
                return 3;
            case SceneName.LevelFailed:
                return 4;
            default:
                Debug.LogError("Invalid scene name: " + sceneName.ToString());
                return -1;
        }
    }

    public void LoadAnimationStart()
    {
        LoadingObject.SetActive(true);
    }

    public void LoadAnimationEnd()
    {
        LoadingObject.SetActive(false);
    }
}

public enum SceneName
{
    MainMenu,
    GamePlay,
    LevelSelect,
    LevelComplete,
    LevelFailed
}