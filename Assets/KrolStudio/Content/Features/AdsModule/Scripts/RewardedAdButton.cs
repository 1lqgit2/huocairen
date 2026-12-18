using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace KrolStudio
{
    /// <summary>
    /// HUD 上的激励视频按钮（绿色礼盒）：点击弹出确认框，看完抖音激励视频后发放金币奖励。
    /// 只有完整看完广告（AdResult.Success）才发放奖励；中途关闭或加载失败不发奖并给出提示。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class RewardedAdButton : MonoBehaviour
    {
        [SerializeField] private int rewardAmount = 100;

        private Button _button;
        private IAdService _adService;
        private IWalletService _walletService;
        private IPauseManager _pauseManager;
        private ILogService _logService;

        private bool _isBusy;       // 激励视频播放/发奖流程进行中，防止重复触发
        private bool _pausedByMe;   // 弹窗/广告期间是否由本按钮暂停了游戏

        [Inject]
        private void Construct(
            IAdService adService,
            IWalletService walletService,
            IPauseManager pauseManager,
            ILogService logService)
        {
            _adService = adService;
            _walletService = walletService;
            _pauseManager = pauseManager;
            _logService = logService;
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            _button?.onClick.RemoveListener(OnClick);
        }

        private void OnDisable()
        {
            // 异常情况（按钮/场景被隐藏或卸载）下，确保不会把游戏留在暂停状态
            ResumeGameIfNeeded();
        }

        private void OnClick()
        {
            if (_isBusy)
                return;

            PauseGameIfNeeded();

            bool shown = AdConfirm.Show(OnConfirmed, OnCancelled, rewardAmount);
            if (!shown)
            {
                ResumeGameIfNeeded();
                return;
            }

            _logService.Log($"[广告] 打开激励视频确认弹窗，奖励：金币 +{rewardAmount}");
        }

        private void OnCancelled()
        {
            ResumeGameIfNeeded();
            _logService.Log("[广告] 取消观看激励视频");
        }

        private void OnConfirmed()
        {
            // 广告播放期间底层会把 Time.timeScale 置 0 再恢复为 1，这里先恢复游戏自身的暂停状态，避免冲突
            ResumeGameIfNeeded();
            PlayRewardedAsync().Forget();
        }

        private async UniTaskVoid PlayRewardedAsync()
        {
            if (_isBusy)
                return;

            _isBusy = true;
            try
            {
                var result = await _adService.ShowRewardedAsync();
                if (result == AdResult.Success)
                {
                    _walletService.AddAmount(CurrencyType.Coin, rewardAmount, this);
                    _logService.Log($"[广告] 激励视频观看完成，发放奖励：金币 +{rewardAmount}");
                }
                else
                {
                    _logService.LogWarning($"[广告] 激励视频未看完或加载失败（{result}），不发放奖励");
                    AdConfirm.ShowError();
                }
            }
            finally
            {
                _isBusy = false;
            }
        }

        private void PauseGameIfNeeded()
        {
            if (_pauseManager == null || _pauseManager.IsPaused)
                return;

            _pauseManager.Pause();
            _pausedByMe = true;
        }

        private void ResumeGameIfNeeded()
        {
            if (!_pausedByMe)
                return;

            _pausedByMe = false;
            _pauseManager?.Resume();
        }
    }
}
