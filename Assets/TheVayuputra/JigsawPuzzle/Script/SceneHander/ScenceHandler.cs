using System.Collections;
using JigsawPuzzleGame;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Central scene loader. Every Level Selection &lt;-&gt; Play Area transition goes through here and is covered by the
/// shared <see cref="LoadingScreenController"/>, which only fades out once the destination is actually ready.
/// </summary>
public class ScenceHandler : MonoBehaviour
{
    public static ScenceHandler Instance;
    // Legacy loading panel kept serialized so existing scenes do not lose the reference. It is no longer driven.
    [SerializeField] private GameObject LoadingObject;

    public const float SceneLoadDelay = 0.1f;
    private const float LevelReadyTimeout = 20f;

    private bool isLoading;
    public bool IsLoading => isLoading;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (LoadingObject != null)
                LoadingObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void LoadScene(SceneName sceneName)
    {
        LoadScene(sceneName, ResolveKind(sceneName));
    }

    public void LoadScene(SceneName sceneName, LoadingKind kind)
    {
        // Set synchronously so two taps in the same frame cannot start two transitions.
        if (isLoading)
            return;

        isLoading = true;
        StartCoroutine(LoadSceneRoutine(sceneName, kind));
    }

    /// <summary>
    /// Runs <paramref name="work"/> behind the loading screen without reloading a scene (used for NEXT level).
    /// The screen fades out when <paramref name="isReady"/> returns true or the timeout passes.
    /// <paramref name="beforeWork"/>, when given, runs once the loading screen covers the screen and before
    /// <paramref name="work"/> starts (used for the NEXT-level interstitial). It must end on its own.
    /// </summary>
    public bool RunBehindLoading(LoadingKind kind, System.Action work, System.Func<bool> isReady,
        float timeout = LevelReadyTimeout, System.Func<IEnumerator> beforeWork = null)
    {
        if (isLoading)
            return false;

        isLoading = true;
        StartCoroutine(RunBehindLoadingRoutine(kind, work, isReady, timeout, beforeWork));
        return true;
    }

    private IEnumerator RunBehindLoadingRoutine(LoadingKind kind, System.Action work, System.Func<bool> isReady,
        float timeout, System.Func<IEnumerator> beforeWork)
    {
        LoadingScreenController loading = LoadingScreenController.Ensure();
        loading.Show(kind);
        yield return new WaitForSecondsRealtime(0.28f);

        if (beforeWork != null)
        {
            IEnumerator step = null;
            try
            {
                step = beforeWork();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            if (step != null)
                yield return step;
        }

        loading.SetProgress(0.2f);
        bool workFailed = false;
        try
        {
            work?.Invoke();
        }
        catch (System.Exception e)
        {
            // Never leave the player stuck behind the loading screen.
            Debug.LogException(e);
            workFailed = true;
        }

        // The bar creeps toward (but never reaches) 100% until the level reports ready; Dismiss completes it.
        float elapsed = 0f;
        while (!workFailed && isReady != null && !isReady() && elapsed < timeout)
        {
            elapsed += Time.unscaledDeltaTime;
            loading.SetProgress(Mathf.Min(0.92f, 0.2f + 0.72f * (1f - Mathf.Exp(-elapsed * 1.5f))));
            yield return null;
        }

        if (elapsed >= timeout)
            Debug.LogWarning("[ScenceHandler] " + kind + " did not report ready in time; revealing anyway.");

        yield return loading.Dismiss();
        isLoading = false;
    }

    private static LoadingKind ResolveKind(SceneName target)
    {
        string current = SceneManager.GetActiveScene().name;
        if (target == SceneName.GamePlay)
            return LoadingKind.EnterLevel;
        if (target == SceneName.MainMenu && current == "Gameplay")
            return LoadingKind.ExitLevel;
        return LoadingKind.Generic;
    }

    private IEnumerator LoadSceneRoutine(SceneName sceneName, LoadingKind kind)
    {
        int buildIndex = LoadSceneIndex(sceneName);
        if (buildIndex < 0)
        {
            isLoading = false;
            yield break;
        }

        // Make sure progress made on the play area is on disk before the scene is torn down.
        GameData.Flush();

        LoadingScreenController loading = LoadingScreenController.Ensure();
        loading.Show(kind);
        // Let the cover fade in before the (hitchy) scene load begins.
        yield return new WaitForSecondsRealtime(0.28f);

        bool levelReady = sceneName != SceneName.GamePlay || LevelManager.Instance == null;
        UnityAction onLevelStart = () => levelReady = true;
        LevelManager listenedManager = null;
        if (!levelReady)
        {
            listenedManager = LevelManager.Instance;
            listenedManager.OnLevelStart.AddListener(onLevelStart);
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
        if (operation == null)
        {
            Debug.LogError("Unable to load scene " + sceneName);
            if (listenedManager != null)
                listenedManager.OnLevelStart.RemoveListener(onLevelStart);
            yield return loading.FadeOut();
            isLoading = false;
            yield break;
        }

        operation.allowSceneActivation = false;
        while (operation.progress < 0.9f)
        {
            loading.SetProgress(operation.progress / 0.9f * 0.7f);
            yield return null;
        }

        loading.SetProgress(0.72f);
        operation.allowSceneActivation = true;
        while (!operation.isDone)
            yield return null;

        // Destination ready: the play area waits for its level to be generated, other screens for their Start().
        if (sceneName == SceneName.GamePlay)
        {
            float elapsed = 0f;
            while (!levelReady && elapsed < LevelReadyTimeout)
            {
                elapsed += Time.unscaledDeltaTime;
                loading.SetProgress(Mathf.Min(0.96f, 0.72f + elapsed * 0.2f));
                yield return null;
            }

            if (!levelReady)
                Debug.LogWarning("[ScenceHandler] Level did not report ready in time; revealing play area anyway.");
        }
        else
        {
            for (int i = 0; i < 3; i++)
                yield return null;
        }

        if (listenedManager != null)
            listenedManager.OnLevelStart.RemoveListener(onLevelStart);

        yield return loading.Dismiss();
        isLoading = false;
    }

    public int LoadSceneIndex(SceneName sceneName)
    {
        switch (sceneName)
        {
            case SceneName.MainMenu:
                return FindBuildIndex(SceneName.MainMenu.ToString());
            case SceneName.GamePlay:
                return FindBuildIndex("Gameplay");
            case SceneName.LevelSelect:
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

    private static int FindBuildIndex(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                return i;
        }

        Debug.LogError("Scene is not in Build Settings: " + sceneName);
        return -1;
    }

    // Kept for existing callers; the shared loading screen replaced the legacy panel.
    public void LoadAnimationStart() { }
    public void LoadAnimationEnd() { }
}

public enum SceneName
{
    MainMenu,
    GamePlay,
    LevelSelect,
    LevelComplete,
    LevelFailed
}
