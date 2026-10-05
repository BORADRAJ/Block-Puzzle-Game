using System.Collections;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScenceHandler : MonoBehaviour
{
    public static ScenceHandler Instance;
    [SerializeField] private GameObject LoadingObject;

    public const float SceneLoadDelay = 0.1f;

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

    private bool isLoading;

    public void LoadScene(SceneName sceneName)
    {
        if (isLoading)
            return;

        StartCoroutine(LoadSceneAsync(sceneName));
    }

    public IEnumerator LoadSceneAsync(SceneName sceneName)
    {
        float startTime = Time.realtimeSinceStartup;
        isLoading = true;
        AsyncOperation operation = SceneManager.LoadSceneAsync(LoadSceneIndex(sceneName), LoadSceneMode.Single);
        if (operation == null)
        {
            Debug.LogError("Unable to load scene " + sceneName.ToString());
            isLoading = false;
            yield break;
        }
        //float StartTime = SceneLoadDelay - (Time.realtimeSinceStartup - startTime);
        //if (startTime > 0)
        //{
        //    yield return new WaitForSecondsRealtime(startTime);
        //}

        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
            yield return null;

        operation.allowSceneActivation = true;
        while (!operation.isDone)
            yield return new WaitForSeconds(0.1f);

        LoadAnimationEnd();
        isLoading = false;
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