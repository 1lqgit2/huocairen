using Cysharp.Threading.Tasks;

namespace KrolStudio
{
    /// <summary>
    /// 游戏广告服务接口。底层统一由抖音小游戏广告（AdSDK / AdManager）实现。
    /// </summary>
    public interface IAdService
    {
        bool IsInitialized { get; }

        /// <param name="placement">展示时机，仅用于日志定位（如「关卡完成」「关卡失败」）</param>
        UniTask<AdResult> ShowInterstitialAsync(string placement);

        /// <summary>播放激励视频；仅当完整看完返回 Success，中途关闭/失败返回 Failed。</summary>
        UniTask<AdResult> ShowRewardedAsync();
    }
}
