using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// ガチャAPI（POST /api/v1/gacha/exec）へリクエストを送信し、抽選結果を取得するクライアント。
/// </summary>
public class GachaClient : MonoBehaviour
{
    [Header("サーバー設定")]
    [SerializeField] private string baseUrl = "http://localhost:5459";
    [SerializeField, Min(1f)] private float timeoutSeconds = 15f;

    [Header("デバッグ実行設定")]
    [SerializeField] private bool runTestOnStart = true;
    [SerializeField] private int testGachaId = 1;
    [SerializeField] private int testCount = 10;

    // 通信中の多重送信を防ぐためのフラグ
    public bool IsRequesting { get; private set; }

    private void Start()
    {
        if (!runTestOnStart)
        {
            return;
        }

        // 動作確認用の初期実行（本番UIとつなぐ際は runTestOnStart を false にする）
        ExecuteGacha(testGachaId, testCount, response =>
        {
            if (response != null)
            {
                Debug.Log($"[GachaClient] テスト実行完了: {response.results?.Count ?? 0}件取得");
            }
            else
            {
                Debug.LogError("[GachaClient] テスト実行失敗: レスポンスが null です");
            }
        });
    }

    /// <summary>
    /// ガチャを実行し、完了時にコールバックへ結果を返します。
    /// </summary>
    public Coroutine ExecuteGacha(int gachaId, int count, Action<GachaExecResponse> onCompleted = null)
    {
        return StartCoroutine(ExecuteGachaRoutine(gachaId, count, onCompleted));
    }

    public IEnumerator ExecuteGachaRoutine(int gachaId, int count, Action<GachaExecResponse> onCompleted = null)
    {
        if (IsRequesting)
        {
            Debug.LogWarning("[GachaClient] 現在通信中のため、新規リクエストをスキップしました。");
            onCompleted?.Invoke(null);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            Debug.LogError("[GachaClient] baseUrl が設定されていません。");
            onCompleted?.Invoke(null);
            yield break;
        }

        if (count <= 0)
        {
            Debug.LogError($"[GachaClient] count は1以上を指定してください（指定値: {count}）。");
            onCompleted?.Invoke(null);
            yield break;
        }

        IsRequesting = true;

        // 末尾スラッシュの有無による二重スラッシュを防ぐ
        string url = $"{baseUrl.TrimEnd('/')}/api/v1/gacha/exec";
        var payload = new GachaExecRequest
        {
            gachaId = gachaId,
            count = count
        };

        string jsonBody = JsonUtility.ToJson(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        Debug.Log($"[GachaClient] POST送信開始: {url} | gachaId={gachaId}, count={count}");

        using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            request.timeout = Mathf.Max(1, Mathf.CeilToInt(timeoutSeconds));

            yield return request.SendWebRequest();

            string responseJson = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[GachaClient] 通信エラー: {request.error} (HTTP {request.responseCode})\n{responseJson}");
                IsRequesting = false;
                onCompleted?.Invoke(null);
                yield break;
            }

            Debug.Log($"[GachaClient] 受信JSON: {responseJson}");

            // Unity標準の JsonUtility でレスポンスJSONをモデルへ変換
            GachaExecResponse response = null;
            try
            {
                response = JsonUtility.FromJson<GachaExecResponse>(responseJson);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GachaClient] JSONパース例外: {ex.Message}\n生データ: {responseJson}");
                IsRequesting = false;
                onCompleted?.Invoke(null);
                yield break;
            }

            if (response == null)
            {
                Debug.LogError($"[GachaClient] JSONパース結果が null です。\n生データ: {responseJson}");
                IsRequesting = false;
                onCompleted?.Invoke(null);
                yield break;
            }

            LogGachaResponse(response);
            IsRequesting = false;
            onCompleted?.Invoke(response);
        }
    }

    // 抽選サマリーと排出アイテム一覧をコンソールに出力する
    private void LogGachaResponse(GachaExecResponse response)
    {
        int resultCount = response.results != null ? response.results.Count : 0;
        Debug.Log(
            $"[GachaClient] 抽選完了: {resultCount}件 | " +
            $"無料石:{response.remainingFreeGem} / 有償石:{response.remainingPaidGem} / 天井:{response.pityCount}"
        );

        if (response.results == null)
        {
            return;
        }

        for (int i = 0; i < response.results.Count; i++)
        {
            var item = response.results[i];
            Debug.Log($"  [{i + 1}] ★{item.rarity} {item.name} (ID:{item.itemId}, 数量:{item.count}, New:{item.isNew})");
        }
    }
}