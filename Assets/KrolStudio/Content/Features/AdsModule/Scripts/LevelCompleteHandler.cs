using System;
using Cysharp.Threading.Tasks;
using Zenject;

namespace KrolStudio
{
    public class LevelCompleteHandler : IInitializable
    {
        private readonly IAdService _adService;
        private readonly ILogService _logService;

        [Inject]
        public LevelCompleteHandler(
            IAdService adService,
            ILogService logService)
        {
            _adService = adService;
            _logService = logService;
        }

        public void Initialize() { }

        public async UniTask OnLevelComplete()
        {
            var result = await _adService.ShowInterstitialAsync("关卡完成");

            switch (result)
            {
                case AdResult.Success:
                    _logService.Log("[Ad] Interstitial shown.");
                    break;
                case AdResult.Skipped:
                    _logService.Log("[Ad] Interstitial skipped.");
                    break;
                case AdResult.Failed:
                    _logService.LogWarning("[Ad] Interstitial not ready.");
                    break;
            }
        }

        public async UniTask OnWatchAdClicked(Action onSuccess)
        {
            var result = await _adService.ShowRewardedAsync();
            if (result == AdResult.Success)
                onSuccess?.Invoke();
        }
    }
}
