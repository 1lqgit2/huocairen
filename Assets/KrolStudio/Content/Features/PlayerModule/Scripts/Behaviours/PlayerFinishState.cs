using Cysharp.Threading.Tasks;

namespace KrolStudio
{
    public class PlayerFinishState : IState
    {
        private readonly IUIScreenNavigationService _navigation;
        private readonly PlayerChaseTargetModel _playerChaseTarget;
        private readonly PlayerEffectsModel _playerEffects;
        private readonly LevelCompleteHandler _levelCompleteHandler;

        public PlayerFinishState(
            IUIScreenNavigationService navigation,
            PlayerChaseTargetModel playerChaseTarget,
            PlayerEffectsModel playerEffects,
            LevelCompleteHandler levelCompleteHandler)
        {
            _navigation = navigation;
            _playerChaseTarget = playerChaseTarget;
            _playerEffects = playerEffects;
            _levelCompleteHandler = levelCompleteHandler;
        }

        public async UniTask Enter()
        {
            _playerChaseTarget.Value.IsOnFinish = true;
            _playerEffects.Value.PlayConfetti();

            // 过关后展示抖音插屏广告
            await _levelCompleteHandler.OnLevelComplete();
            _navigation.Push<CompleteView>().Forget();
        }

        public UniTask Exit()
        {
            return default;
        }
    }
}
