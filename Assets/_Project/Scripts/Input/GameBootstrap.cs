#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Input
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";

        [Tooltip("Where a new game starts (F4-01). The sandbox until the prologue exists (F5-01).")]
        [SerializeField] private RoomDestination _newGameStart = new("RoomA", "Spawn_A", "SCN_PrototypeSandbox");

        private InputService? _inputService;
        private GamepadVibration? _vibration;

        private async void Awake()
        {
            Services.Reset();

            _inputService = new InputService();
            Services.Register<IInputService>(_inputService);
            _vibration = new GamepadVibration(_inputService);
            Services.Register<IVibrationService>(_vibration);
            var gameStateService = new GameStateService();
            Services.Register<IGameStateService>(gameStateService);
            var sceneService = new SceneService();
            Services.Register<ISceneService>(sceneService);
            Services.Register<IWorldFlagsService>(new WorldFlagsService());
            Services.Register<IInventoryService>(new Inventory());
            Services.Register(new NoiseSystem());
            Services.Register(new ThreatSounds());
            Services.Register<IGameFlowService>(new GameFlowService(_newGameStart));

            if (BootstrapFlags.PlayFromAnywhere)
            {
                BootstrapFlags.PlayFromAnywhere = false;
                gameStateService.SetState(GameState.Playing);
                return;
            }

            await WaitForTextsAsync();
            await sceneService.LoadAdditiveAsync(MainMenuSceneName, destroyCancellationToken);
            gameStateService.SetState(GameState.MainMenu);
        }

        /// <summary>
        /// The menu must never show text keys, so its texts load first (F2-04). The service is
        /// registered by LocalizationBootstrap.Start() and is ready even if loading fails.
        /// </summary>
        private async Awaitable WaitForTextsAsync()
        {
            await Awaitable.NextFrameAsync(destroyCancellationToken);
            while (Services.TryGet<ILocalizationService>(out var texts) && !texts.IsReady)
                await Awaitable.NextFrameAsync(destroyCancellationToken);
        }

        /// <summary>
        /// Domain reload on entering Play mode is disabled in this project, so the Input System's
        /// static state outlives a Play session. An InputService that is never disposed keeps its
        /// action maps registered as state monitors after Unity destroys their asset on exit;
        /// the next session then throws "Map index out of range" / NullReferenceException on
        /// every mouse move and input becomes unreliable (seen as Z/X, lantern focus and F9 not
        /// responding). Dispose it when Boot goes away.
        /// </summary>
        private void OnDestroy()
        {
            _vibration?.Dispose();
            _vibration = null;
            _inputService?.Dispose();
            _inputService = null;
        }
    }
}
