#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Aurora.Audio
{
    /// <summary>
    /// The game's sound (F4-03), in Boot: music by game state with a tension layer on top, the room's
    /// ambience, the mix of each situation and the volumes from the options.
    ///
    /// It also routes every AudioSource of a scene as it loads. Scenes cannot point at the mixer
    /// themselves: in a build, a bundle carries its own copy of it, deaf to the volumes set here.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour, IAudioService
    {
        private const string AmbiencePrefix = "AMB_"; // rules.md §6 names
        private const string MusicPrefix = "MUS_";

        [SerializeField] private AudioMixer _mixer = null!;
        [SerializeField] private AudioMixerGroup _musicGroup = null!;
        [SerializeField] private AudioMixerGroup _sfxGroup = null!;
        [SerializeField] private AudioMixerGroup _ambienceGroup = null!;

        [Header("Music heard anywhere (the room's own comes from its RoomDefinition)")]
        [SerializeField] private MusicCueDefinition? _menu;
        [SerializeField] private MusicCueDefinition? _tension;
        [SerializeField] private MusicCueDefinition? _chase;
        [SerializeField] private MusicCueDefinition? _boss;
        [SerializeField] private MusicCueDefinition? _memory;

        [Header("Fades, in seconds")]
        [SerializeField] private float _musicFade = 2f;
        [Tooltip("Short: the menu comes after the notice, in silence, and a slow start sounds like a fault.")]
        [SerializeField] private float _menuFade = 0.5f;
        [SerializeField] private float _chaseFade = 1f;
        [SerializeField] private float _silenceFade = 0.4f;
        [SerializeField] private float _tensionFade = 2f;
        [SerializeField] private float _ambienceFade = 1.5f;
        [SerializeField] private float _moodSeconds = 0.4f;

        private FadingVoices _music = null!;
        private FadingVoices _layer = null!;
        private FadingVoices _ambience = null!;
        private MusicCueDefinition? _roomMusic;
        private MusicCueDefinition? _roomAmbience;
        private MusicCueDefinition? _playing;
        private MusicCueDefinition? _playingAmbience;
        private float _layerVolume;
        private AudioMood _mood = AudioMood.Normal;
        private AudioMood _moodFrom = AudioMood.Normal;
        private AudioMood _moodTo = AudioMood.Normal;
        private float _moodProgress = 1f;
        private bool _levelsDirty = true;
        private ISettingsService? _settings;

        public bool MenuOpen { get; set; }
        public bool Hidden { get; set; }
        public bool InMemory { get; set; }

        public bool BossFight { get; set; }

        public MusicTrack Track { get; private set; }
        public float VolumeOf(AudioClip? clip) => _music.VolumeOf(clip) + _ambience.VolumeOf(clip);

        private void Awake()
        {
            _music = new FadingVoices(CreateSources(3, _musicGroup, true));
            _layer = new FadingVoices(CreateSources(1, _musicGroup, true));
            _ambience = new FadingVoices(CreateSources(2, _ambienceGroup, false));
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Start, not Awake: GameBootstrap resets the services in Awake (codespec.md §5.1).
        private void Start()
        {
            Services.Register<IAudioService>(this);
            Services.Register(this);
            for (var i = 0; i < SceneManager.sceneCount; i++)
                Route(SceneManager.GetSceneAt(i));
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_settings != null)
                _settings.Changed -= OnSettingsChanged;
            Services.Unregister<IAudioService>(this);
            Services.Unregister(this);
        }

        /// <summary>Tomás is in this room now. Null = none of its own.</summary>
        public void EnterRoom(MusicCueDefinition? music, MusicCueDefinition? ambience)
        {
            _roomMusic = music;
            _roomAmbience = ambience;
        }

        private void Update()
        {
            if (!Services.TryGet<IGameStateService>(out var gameState))
                return;
            if (_settings == null && Services.TryGet<ISettingsService>(out var settings))
            {
                _settings = settings;
                _settings.Changed += OnSettingsChanged;
                _levelsDirty = true;
            }

            var state = gameState.CurrentState;
            if (state == GameState.MainMenu)
            {
                BossFight = false;
                EnterRoom(null, null);
            }

            var deltaTime = Time.unscaledDeltaTime; // music and fades go on while the game is paused
            UpdateMusic(state);
            UpdateTension();
            UpdateAmbience(state);
            // A door in a chase is still the chase: its ambience must not swell for a moment.
            var moodState = state == GameState.Transition && Track == MusicTrack.Chase ? GameState.Chase : state;
            UpdateMood(AudioMood.For(moodState, Hidden, InMemory), deltaTime);
            _music.Tick(deltaTime);
            _layer.Tick(deltaTime);
            _ambience.Tick(deltaTime);
        }

        private void UpdateMusic(GameState state)
        {
            Track = MusicSelector.Next(Track, state, MenuOpen, InMemory, BossFight);
            var cue = Track switch
            {
                MusicTrack.Menu => _menu,
                MusicTrack.Room => _roomMusic,
                MusicTrack.Chase => _chase,
                MusicTrack.Boss => _boss,
                MusicTrack.Memory => _memory,
                _ => null
            };
            if (cue == _playing)
                return;

            _playing = cue;
            var seconds = Track switch
            {
                MusicTrack.None => _silenceFade,
                MusicTrack.Menu => _menuFade,
                MusicTrack.Chase or MusicTrack.Boss => _chaseFade,
                _ => _musicFade
            };
            Fade(_music, cue, seconds, Track != MusicTrack.Room);
        }

        private void UpdateTension()
        {
            var level = Services.TryGet<IHotelDirector>(out var director) && _roomMusic != null
                ? MusicSelector.TensionLayer(Track, director.Tension)
                : 0f;
            level = Mathf.Round(level * 20f) / 20f; // a new fade only when it can be heard
            if (Mathf.Approximately(level, _layerVolume))
                return;

            _layerVolume = level;
            if (_tension != null)
                _layer.Play(_tension.Clip, _tension.Volume * level, Track == MusicTrack.None ? _silenceFade : _tensionFade);
        }

        private void UpdateAmbience(GameState state)
        {
            var cue = state is GameState.GameOver or GameState.Cutscene ? null : _roomAmbience;
            if (cue == _playingAmbience)
                return;
            _playingAmbience = cue;
            Fade(_ambience, cue, _ambienceFade, false);
        }

        private static void Fade(FadingVoices voices, MusicCueDefinition? cue, float seconds, bool fromStart) =>
            voices.Play(cue != null ? cue.Clip : null, cue != null ? cue.Volume : 0f, seconds, fromStart);

        private void UpdateMood(in AudioMood target, float deltaTime)
        {
            if (!target.Equals(_moodTo))
            {
                _moodFrom = _mood;
                _moodTo = target;
                _moodProgress = 0f;
            }

            if (_moodProgress < 1f)
            {
                _moodProgress = Mathf.Min(1f, _moodProgress + deltaTime / _moodSeconds);
                _mood = AudioMood.Lerp(_moodFrom, _moodTo, _moodProgress);
                _levelsDirty = true;
            }

            if (_levelsDirty)
                ApplyLevels();
        }

        private void OnSettingsChanged() => _levelsDirty = true;

        private void ApplyLevels()
        {
            _levelsDirty = false;
            var sfx = _settings != null ? AudioLevels.ToDecibels(_settings.SfxVolume) : 0f;
            Set(MixerParameters.Music, (_settings != null ? AudioLevels.ToDecibels(_settings.MusicVolume) : 0f) + _mood.MusicDb);
            Set(MixerParameters.Sfx, sfx + _mood.SfxDb);
            Set(MixerParameters.Ambience, (_settings != null ? AudioLevels.ToDecibels(_settings.AmbienceVolume) : 0f) + _mood.AmbienceDb);
            Set(MixerParameters.Ui, sfx);
            if (Application.platform == RuntimePlatform.WebGLPlayer)
                return; // volumes are all a browser supports
            _mixer.SetFloat(MixerParameters.MusicCutoff, _mood.MusicCutoff);
            _mixer.SetFloat(MixerParameters.WorldCutoff, _mood.WorldCutoff);
            _mixer.SetFloat(MixerParameters.WorldReverb, _mood.WorldReverb);
        }

        private void Set(string parameter, float decibels) =>
            _mixer.SetFloat(parameter, Mathf.Max(AudioLevels.SilenceDb, decibels));

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Route(scene);

        private void Route(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
            {
                if (source.outputAudioMixerGroup == null)
                    source.outputAudioMixerGroup = GroupFor(source.clip);
            }
        }

        private AudioMixerGroup GroupFor(AudioClip? clip)
        {
            if (clip == null)
                return _sfxGroup;
            return clip.name.StartsWith(AmbiencePrefix, StringComparison.Ordinal) ? _ambienceGroup
                : clip.name.StartsWith(MusicPrefix, StringComparison.Ordinal) ? _musicGroup : _sfxGroup;
        }

        private AudioSource[] CreateSources(int count, AudioMixerGroup group, bool playsInPause)
        {
            var sources = new AudioSource[count];
            for (var i = 0; i < count; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].outputAudioMixerGroup = group;
                sources[i].ignoreListenerPause = playsInPause;
            }

            return sources;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(AudioMixer mixer, AudioMixerGroup music, AudioMixerGroup sfx, AudioMixerGroup ambience,
            MusicCueDefinition? menu, MusicCueDefinition? tension, MusicCueDefinition? chase, MusicCueDefinition? boss, MusicCueDefinition? memory)
        {
            _mixer = mixer;
            _musicGroup = music;
            _sfxGroup = sfx;
            _ambienceGroup = ambience;
            _menu = menu;
            _tension = tension;
            _chase = chase;
            _boss = boss;
            _memory = memory;
        }
    }
}
