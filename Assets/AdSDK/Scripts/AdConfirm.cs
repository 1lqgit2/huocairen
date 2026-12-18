using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 激励广告确认弹窗。
/// 只负责弹窗展示和「确认 / 返回」交互；真正的激励视频播放与奖励发放由调用方（如 RewardedAdButton）处理。
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;
    [SerializeField] private Text valueText;

    private Action onConfirmed;
    private Action onCancelled;

    /// <summary>
    /// 显示确认弹窗。
    /// </summary>
    /// <param name="onConfirmed">点击「确认」后的回调（由调用方播放激励视频并发放奖励）</param>
    /// <param name="onCancelled">点击「返回」后的回调，可为 null</param>
    /// <param name="rewardAmount">奖励数量，大于 0 时会同步刷新弹窗上的数字</param>
    /// <returns>弹窗是否成功显示</returns>
    public static bool Show(Action onConfirmed, Action onCancelled = null, int rewardAmount = -1)
    {
        if (!EnsureInstance())
            return false;

        instance.onConfirmed = onConfirmed;
        instance.onCancelled = onCancelled;

        if (instance.valueText != null && rewardAmount > 0)
            instance.valueText.text = rewardAmount.ToString();

        instance.gameObject.SetActive(true);
        return true;
    }

    /// <summary>
    /// 广告未看完或加载失败时的轻提示（AdError 预制体，1.5 秒后自动消失）。
    /// </summary>
    public static void ShowError()
    {
        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab == null)
        {
            Debug.LogWarning("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
            return;
        }

        GameObject adErrorInstance = instance != null
            ? Instantiate(adErrorPrefab, instance.transform.position, Quaternion.identity)
            : Instantiate(adErrorPrefab);
        Destroy(adErrorInstance, 1.5f);
    }

    private static bool EnsureInstance()
    {
        if (instance != null)
            return true;

        // 场景里的实例被卸载（例如 UIScene 重新加载）后，这里从 Resources 兜底重建。
        GameObject prefab = Resources.Load<GameObject>("AdConfirm");
        if (prefab == null)
        {
            Debug.LogError("AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
            return false;
        }

        GameObject adConfirmInstance = Instantiate(prefab);
        instance = adConfirmInstance.GetComponent<AdConfirm>();

        if (instance == null)
        {
            Debug.LogError("AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
            Destroy(adConfirmInstance);
            return false;
        }

        return true;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        gameObject.SetActive(false);
        btnClose?.onClick.AddListener(OnClose);
        btnConfirm?.onClick.AddListener(OnConfirm);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;

        btnClose?.onClick.RemoveListener(OnClose);
        btnConfirm?.onClick.RemoveListener(OnConfirm);
    }

    private void OnClose()
    {
        var cancelled = onCancelled;
        Hide();
        cancelled?.Invoke();
    }

    private void OnConfirm()
    {
        var confirmed = onConfirmed;
        Hide();
        confirmed?.Invoke();
    }

    private void Hide()
    {
        onConfirmed = null;
        onCancelled = null;
        gameObject.SetActive(false);
    }
}
