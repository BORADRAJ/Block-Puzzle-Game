using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace JigsawPuzzleGame.Cloud
{
    public enum CloudError { None, Offline, Unauthorized, Forbidden, Conflict, NotFound, Busy, Failed }

    public sealed class CloudResponse
    {
        public CloudError error;
        public long code;
        public string message = string.Empty;
        public Dictionary<string, object> json;
        public bool Ok => error == CloudError.None;
    }

    /// <summary>One HTTPS request, with the answer reduced to what the sync logic needs to know.</summary>
    public static class CloudHttp
    {
        private const int TimeoutSeconds = 20;

#if UNITY_EDITOR
        /// <summary>Tests only: behave as if there were no network, or lose the answer of the next writes.</summary>
        public static bool OfflineForTesting;
        public static int LoseAnswersForTesting;
        /// <summary>Tests only: runs once, between reading the cloud copy and writing it.</summary>
        public static System.Func<Task> BeforeCommitForTesting;
#endif

        public static Task<CloudResponse> Send(string method, string url, string body, string contentType, string bearer) =>
            Send(method, url, body, contentType, bearer, null);

        /// <summary>As above, with extra request headers (for example Firebase Installations' own auth scheme).</summary>
        public static async Task<CloudResponse> Send(string method, string url, string body, string contentType, string bearer,
            IDictionary<string, string> headers)
        {
#if UNITY_EDITOR
            if (OfflineForTesting)
                return new CloudResponse { error = CloudError.Offline, message = "offline (test)" };
            if (BeforeCommitForTesting != null && url.EndsWith(":commit", System.StringComparison.Ordinal))
            {
                System.Func<Task> hook = BeforeCommitForTesting;
                BeforeCommitForTesting = null;
                await hook();
            }
#endif
            using (UnityWebRequest request = new UnityWebRequest(url, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = TimeoutSeconds;
                if (body != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                    request.SetRequestHeader("Content-Type", contentType);
                }
                if (!string.IsNullOrEmpty(bearer))
                    request.SetRequestHeader("Authorization", "Bearer " + bearer);
                if (headers != null)
                    foreach (KeyValuePair<string, string> header in headers)
                        request.SetRequestHeader(header.Key, header.Value);

                TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
                UnityWebRequestAsyncOperation op = request.SendWebRequest();
                op.completed += _ => done.TrySetResult(true);
                await done.Task;

#if UNITY_EDITOR
                if (LoseAnswersForTesting > 0 && url.EndsWith(":commit", System.StringComparison.Ordinal))
                {
                    LoseAnswersForTesting--;
                    return new CloudResponse { error = CloudError.Offline, message = "answer lost (test)" };
                }
#endif
                CloudResponse response = new CloudResponse
                {
                    code = request.responseCode,
                    json = CloudJson.ParseObject(request.downloadHandler.text),
                };
                if (request.result == UnityWebRequest.Result.ConnectionError || request.responseCode == 0)
                {
                    response.error = CloudError.Offline;
                    response.message = request.error;
                    return response;
                }
                if (request.responseCode >= 200 && request.responseCode < 300)
                    return response;

                Dictionary<string, object> error = CloudJson.Map(response.json, "error");
                response.message = CloudJson.Str(error, "message", request.error);
                response.error = Classify(request.responseCode, CloudJson.Str(error, "status"));
                return response;
            }
        }

        private static CloudError Classify(long code, string status)
        {
            if (status == "FAILED_PRECONDITION" || status == "ABORTED" || status == "ALREADY_EXISTS")
                return CloudError.Conflict;
            switch (code)
            {
                case 401: return CloudError.Unauthorized;
                case 403: return CloudError.Forbidden;
                case 404: return CloudError.NotFound;
                case 409: return CloudError.Conflict;
                case 429: return CloudError.Busy;
                default: return code >= 500 ? CloudError.Busy : CloudError.Failed;
            }
        }
    }
}
