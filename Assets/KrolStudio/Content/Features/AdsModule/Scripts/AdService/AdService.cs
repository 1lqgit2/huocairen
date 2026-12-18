using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace KrolStudio
{
    /// <summary>
    /// 游戏广告服务：全部转发到抖音小游戏广告（AdSDK / AdManager）。
    /// 广告位（小游戏 AppId、激励视频、插屏）配置在 BootstrapScene 的 AdManager 组件上。
    /// </summary>
    public class AdService : IAdService
    {
        private readonly ILogService _logService;

#if !UNITY_EDITOR
        private float _lastRewardedRequestTime = float.NegativeInfinity;
#endif

        public bool IsInitialized => AdManager.Instance != null;

        [Inject]
        public AdService(ILogService logService)
        {
            _logService = logService;
        }

        public UniTask<AdResult> ShowInterstitialAsync(string placement)
        {
#if UNITY_EDITOR
            _logService.Log($"[Ad] 编辑器环境，模拟抖音插屏广告（{placement}）。");
            return UniTask.FromResult(AdResult.Success);
#else
            var adManager = AdManager.Instance;
            if (adManager == null)
            {
                _logService.LogWarning("[Ad] 场景中不存在 AdManager，无法展示抖音插屏广告。");
                return UniTask.FromResult(AdResult.Failed);
            }

            _logService.Log($"[Ad] 请求抖音插屏广告（{placement}）。");
            if (!adManager.ShowInterstitialAd())
            {
                // 15s 启动保护 / 30s 展示间隔 / 尚未加载完成时会被底层跳过，属于正常限频
                _logService.Log($"[Ad] 插屏广告本次未展示（{placement}），可能未到间隔或尚未加载完成。");
                return UniTask.FromResult(AdResult.Skipped);
            }

            return UniTask.FromResult(AdResult.Success);
#endif
        }

        public UniTask<AdResult> ShowRewardedAsync()
        {
#if UNITY_EDITOR
            _logService.Log("[Ad] 编辑器环境，模拟抖音激励视频观看完成。");
            return UniTask.FromResult(AdResult.Success);
#else
            var adManager = AdManager.Instance;
            if (adManager == null)
            {
                _logService.LogWarning("[Ad] 场景中不存在 AdManager，无法展示抖音激励视频。");
                return UniTask.FromResult(AdResult.Failed);
            }

            // AdManager 限制 0.5 秒内只能触发一次，被拦截时不会回调；这里提前拦掉避免一直等待。
            if (Time.unscaledTime - _lastRewardedRequestTime < 0.5f)
                return UniTask.FromResult(AdResult.Failed);
            _lastRewardedRequestTime = Time.unscaledTime;

            var completion = new UniTaskCompletionSource<AdResult>();
            adManager.ShowRewardedVideoAd(
                () => completion.TrySetResult(AdResult.Success),
                error =>
                {
                    _logService.LogWarning($"[Ad] 抖音激励视频未完成：{error}");
                    completion.TrySetResult(AdResult.Failed);
                });

            return completion.Task;
#endif
        }
    }
}
