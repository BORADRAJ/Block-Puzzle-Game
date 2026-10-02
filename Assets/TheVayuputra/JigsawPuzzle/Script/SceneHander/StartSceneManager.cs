using JigsawPuzzleGame;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartSceneManager : MonoBehaviour
{
    public StartSceneHandler startSceneHandler;
    private float progress=2f;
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
        float startTime = progress;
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
            yield return null;
        } while (startTime- Time.deltaTime > 0)
        {
            startTime -= Time.deltaTime;
            var Dtara = 1 -(startTime / progress);
            startSceneHandler?.ProgressFill(Dtara);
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
