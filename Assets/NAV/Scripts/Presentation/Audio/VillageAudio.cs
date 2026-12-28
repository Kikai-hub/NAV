using System.Collections.Generic;
using NAV.Core.Settings;
using NAV.Gameplay.Building;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Npc.Jobs;
using NAV.Gameplay.Settlements;
using NAV.Presentation.Combat;
using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// The village's sounds and dust (VILLAGE_PLAN V11, 7.3 / 7.4): the builder's knocks and the dust of each piece he
    /// puts up, the woodcutter's blows, the herbalist's and hunter's rustle, the hunter's bowstring, a horn when the
    /// village is founded or grows, and the dialogue's mumble (Blip). The clips are synthesised placeholders like the
    /// combat ones (no village audio assets yet) - swap them for recordings here. On the Settlement object.
    /// </summary>
    public class VillageAudio : MonoBehaviour
    {
        private const int Rate = 44100;
        private const int Voices = 8;
        private const float HearingDistance = 30f;

        private static VillageAudio _instance;

        private readonly List<AudioSource> _sources = new();
        private AudioSource _flat;
        private AudioClip[] _knock;
        private AudioClip[] _rustle;
        private AudioClip[] _twang;
        private AudioClip[] _blips;
        private AudioClip[] _femaleBlips;
        private AudioSource _voice;
        private float _voiceUntil;
        private AudioClip[] _horn;
        private AudioClip[] _placed;
        private AudioClip[] _chop;
        private AudioClip[] _creak;
        private ImpactEffects _impacts;
        private Settlement _settlement;
        private int _next;
        private float _nextPoll;
        private float _nextBlip;
        private readonly Dictionary<NpcActor, float> _nextWork = new();
        private readonly HashSet<WoodcutterJob> _woodcutters = new();
        private readonly HashSet<HunterJob> _hunters = new();

        private const float VoiceVolume = 0.45f;
        private const float VoiceFade = 0.25f;

        /// <summary>The speaker's mumble while the dialogue window types their line (call it as letters appear): a
        /// random phrase in a man's or a woman's voice, faded out once the typing stops.</summary>
        public static void Blip(bool female)
        {
            if (_instance == null || _instance._voice == null)
            {
                return;
            }

            _instance._voiceUntil = Time.unscaledTime + 0.2f;
            AudioSource voice = _instance._voice;
            if (voice.isPlaying || Time.unscaledTime < _instance._nextBlip)
            {
                voice.volume = VoiceVolume * GameSettings.GetVolume(AudioCategory.Effects);
                return;
            }

            _instance._nextBlip = Time.unscaledTime + 0.07f;
            voice.clip = SoundFiles.Pick(female ? _instance._femaleBlips : _instance._blips);
            voice.pitch = 1f + Random.Range(-0.05f, 0.05f);
            voice.volume = VoiceVolume * GameSettings.GetVolume(AudioCategory.Effects);
            voice.Play();
        }

        private void FadeVoice()
        {
            if (!_voice.isPlaying || Time.unscaledTime < _voiceUntil)
            {
                return;
            }

            _voice.volume -= VoiceVolume * Time.unscaledDeltaTime / VoiceFade;
            if (_voice.volume <= 0.001f)
            {
                _voice.Stop();
            }
        }

        // The scene's own effects, with their materials - a second ImpactEffects added from code had none and
        // drew everything magenta (developer, 2026-12-19).
        private ImpactEffects Impacts => _impacts != null ? _impacts : _impacts = FindAnyObjectByType<ImpactEffects>();

        private void Awake()
        {
            _instance = this;
            _settlement = GetComponent<Settlement>();
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject($"Village Voice {i}");
                go.transform.SetParent(transform, false);
                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = HearingDistance;
                source.dopplerLevel = 0f;
                _sources.Add(source);
            }

            _flat = gameObject.AddComponent<AudioSource>();
            _flat.playOnAwake = false;
            _flat.spatialBlend = 0f;
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _knock = Variations("Knock", 0.3f, 4, (t, n, p) => (Mathf.Sin(6.283f * 260f * p * t) * 0.6f + Mathf.Sin(6.283f * 530f * p * t) * 0.3f) * Mathf.Exp(-t * 24f) + n * 0.5f * Mathf.Exp(-t * 90f));
            _rustle = Variations("Rustle", 0.45f, 3, (t, n, p) => n * 0.35f * Mathf.Sin(Mathf.PI * t / 0.45f) * (0.6f + 0.4f * Mathf.Sin(40f * p * t)));
            _twang = Variations("Twang", 0.4f, 2, (t, n, p) => Mathf.Sin(6.283f * (190f - 60f * t) * p * t) * Mathf.Exp(-t * 14f) * 0.7f + n * 0.2f * Mathf.Exp(-t * 60f));
            _blips = Variations("Blip", 0.07f, 5, (t, n, p) => Mathf.Sin(6.283f * 320f * p * t) * Mathf.Sin(Mathf.PI * t / 0.07f) * 0.6f);
            // A rising two-note horn call with a few overtones.
            _horn = Variations("Horn", 2.6f, 1, (t, n, p) =>
            {
                float note = t < 0.9f ? 196f : 294f;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((2.6f - t) / 0.8f);
                float wave = Mathf.Sin(6.283f * note * t) + 0.5f * Mathf.Sin(6.283f * note * 2f * t) + 0.25f * Mathf.Sin(6.283f * note * 3f * t);
                return wave * env * 0.3f;
            });
            _creak = Variations("Creak", 0.9f, 3, (t, n, p) =>
                (Mathf.Sin(6.283f * (95f + 45f * t) * p * t + 2.5f * Mathf.Sin(6.283f * 23f * t)) * 0.45f + n * 0.12f) * Mathf.Sin(Mathf.PI * t / 0.9f));

            // Recordings put into Resources/Audio/<name> replace these (SoundFiles).
            _placed = SoundVariants.Expand(SoundFiles.Or("piece_placed", _knock));
            _chop = SoundVariants.Expand(SoundFiles.Or("axe_chop", _knock));
            _knock = SoundFiles.Or("build_hammer", _knock);
            _rustle = SoundFiles.Or("gather_rustle", _rustle);
            _twang = SoundFiles.Or("bow_shot", _twang);
            _blips = SoundFiles.Or("dialogue_blip/male", _blips);
            _femaleBlips = SoundFiles.Or("dialogue_blip/female", _blips);
            _horn = SoundFiles.Or("village_horn", _horn);
            _creak = SoundFiles.Or("gate_creak", _creak);
        }

        private void OnEnable()
        {
            PiecePlacer.VillagePiecePlaced += HandlePiecePlaced;
            BuildingDoor.AnyMoved += HandleDoor;
            BuildingPiece.AnyDamaged += HandlePieceDamaged;
            BuildingPiece.AnyBroken += HandlePieceBroken;
            BuildingPiece.AnyRepaired += HandlePieceRepaired;
            if (_settlement != null)
            {
                _settlement.Founded += HandleGrown;
                _settlement.LevelChanged += HandleGrown;
            }
        }

        private void OnDisable()
        {
            PiecePlacer.VillagePiecePlaced -= HandlePiecePlaced;
            BuildingDoor.AnyMoved -= HandleDoor;
            BuildingPiece.AnyDamaged -= HandlePieceDamaged;
            BuildingPiece.AnyBroken -= HandlePieceBroken;
            BuildingPiece.AnyRepaired -= HandlePieceRepaired;
            if (_settlement != null)
            {
                _settlement.Founded -= HandleGrown;
                _settlement.LevelChanged -= HandleGrown;
            }

            foreach (WoodcutterJob job in _woodcutters)
            {
                if (job != null)
                {
                    job.Struck -= HandleStruck;
                }
            }

            _woodcutters.Clear();
            _hunters.Clear();
        }

        private void HandlePiecePlaced(BuildingPiece piece)
        {
            Vector3 at = piece.transform.position;
            Play(_placed, at, 0.9f);
            Impacts?.DustCloud(at, 0.9f, 6, new Color(0.62f, 0.55f, 0.43f, 0.6f));
        }

        // Any building, the player's too: struck, broken, mended.
        private void HandlePieceDamaged(BuildingPiece piece, Vector3 at)
        {
            Play(_chop, at, 0.9f);
            Impacts?.Wood(at, Vector3.up, 1f);
        }

        private void HandlePieceBroken(BuildingPiece piece)
        {
            Vector3 at = piece.transform.position;
            Play(_placed, at, 1f);
            Impacts?.Wood(at, Vector3.up, 2.5f);
            Impacts?.DustCloud(at, 1.2f, 12, new Color(0.62f, 0.55f, 0.43f, 0.7f));
        }

        private void HandlePieceRepaired(BuildingPiece piece) => Play(_knock, piece.transform.position, 0.9f);

        private void HandleGrown(Settlement village)
        {
            _flat.pitch = 1f;
            _flat.PlayOneShot(SoundFiles.Pick(_horn), 0.5f * GameSettings.GetVolume(AudioCategory.Effects));
        }

        private void HandleDoor(BuildingDoor door, bool open) => Play(_creak, door.transform.position + Vector3.up, 0.6f);

        private void HandleStruck(Vector3 at)
        {
            Play(_chop, at, 1f);
            Impacts?.Wood(at, Vector3.up, 1f);
        }

        private void Update()
        {
            FadeVoice();
            if (Time.time < _nextPoll || NpcManager.Instance == null)
            {
                return;
            }

            _nextPoll = Time.time + 0.2f;
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            foreach (NpcActor actor in NpcManager.Instance.Residents)
            {
                if (actor == null)
                {
                    continue;
                }

                Watch(actor);
                if (camera == null || (actor.transform.position - camera.transform.position).sqrMagnitude > HearingDistance * HearingDistance)
                {
                    continue;
                }

                var brain = actor.GetComponent<NpcBrain>();
                NpcTradeDefinition trade = actor.Definition != null ? actor.Definition.Trade : null;
                if (brain == null || brain.State != NpcBrainState.Working || trade == null)
                {
                    continue;
                }

                NpcWorkStyle style = brain.Job?.StyleNow ?? trade.WorkStyle;
                if ((style != NpcWorkStyle.Hammer && style != NpcWorkStyle.Gather) || (_nextWork.TryGetValue(actor, out float due) && Time.time < due))
                {
                    continue; // the axe and the bow sound on their own blows
                }

                Vector3 hands = actor.transform.position + actor.transform.forward * 0.5f + Vector3.up * 0.6f;
                if (style == NpcWorkStyle.Hammer)
                {
                    _nextWork[actor] = Time.time + 1.1f;
                    Play(_knock, hands, 0.7f);
                    Impacts?.DustCloud(hands, 0.25f, 2, new Color(0.62f, 0.55f, 0.43f, 0.5f));
                }
                else
                {
                    _nextWork[actor] = Time.time + 1.6f;
                    Play(_rustle, hands, 0.5f);
                }
            }
        }

        /// <summary>Listens to a resident's blows / arrows (their job is added at spawn).</summary>
        private void Watch(NpcActor actor)
        {
            if (actor.TryGetComponent(out WoodcutterJob woodcutter) && _woodcutters.Add(woodcutter))
            {
                woodcutter.Struck += HandleStruck;
            }

            if (actor.TryGetComponent(out HunterJob hunter) && _hunters.Add(hunter))
            {
                Transform body = actor.transform;
                hunter.Loosed += () => Play(_twang, body.position + Vector3.up * 1.3f, 0.8f);
            }
        }

        private void Play(AudioClip[] clips, Vector3 at, float volume)
        {
            AudioSource source = _sources[_next];
            _next = (_next + 1) % _sources.Count;
            source.transform.position = at;
            source.clip = SoundFiles.Pick(clips);
            source.volume = volume * GameSettings.GetVolume(AudioCategory.Effects);
            source.pitch = 1f + Random.Range(-0.08f, 0.08f);
            source.Play();
        }

        private static AudioClip[] Variations(string name, float seconds, int count, System.Func<float, float, float, float> wave)
        {
            var clips = new AudioClip[count];
            for (int v = 0; v < count; v++)
            {
                var random = new System.Random(v * 977 + name.Length);
                var data = new float[Mathf.CeilToInt(seconds * Rate)];
                float pitch = 1f + v * 0.06f;
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] = Mathf.Clamp(wave(i / (float)Rate, (float)(random.NextDouble() * 2.0 - 1.0), pitch), -1f, 1f);
                }

                clips[v] = AudioClip.Create($"{name} {v}", data.Length, 1, Rate, false);
                clips[v].SetData(data, 0);
            }

            return clips;
        }
    }
}
