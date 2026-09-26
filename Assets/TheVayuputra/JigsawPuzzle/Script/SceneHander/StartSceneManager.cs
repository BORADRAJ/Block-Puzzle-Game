using JigsawPuzzleGame;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartSceneManager : MonoBehaviour
{
    public StartSceneHandler startSceneHandler;

    private bool isLoading;
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
    private void Start()
    {
        StartCoroutine(LoadSceneAsync());
    }

    public IEnumerator LoadSceneAsync()
    {
        SceneName sceneName = GameData.CurrentLevel > 1
            ? SceneName.MainMenu
            : SceneName.GamePlay;

        isLoading = true;
        startSceneHandler?.ProgressFill(0f);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName.ToString());
        if (operation == null)
        {
            isLoading = false;
            yield break;
        }

        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            startSceneHandler?.ProgressFill(Mathf.Clamp01(operation.progress / 0.9f));
            yield return null;
        }

        operation.allowSceneActivation = true;
        while (!operation.isDone)
            yield return null;

        startSceneHandler?.ProgressFill(1f);
        isLoading = false;

        if (startSceneHandler != null)
            startSceneHandler.gameObject.SetActive(false);
    }
}
