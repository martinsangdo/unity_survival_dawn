using UnityEngine;
using State = Torchlight.GameManager.State;

namespace Torchlight
{
    public enum Cue
    {
        Click, Order, Chop, Step, Delivery, Sword, Arrow, Explosion, BossArrival, BossAttack,
        BossDefeat, Refuel, Recruit, Upgrade, Build, GuideDone, LowFuel
    }

    // All sounds are 2D. The camera can pan far from camp without losing warnings.
    public sealed class GameAudio : MonoBehaviour
    {
        GameManager game;
        AudioSource score, march, siege, result, fire, forest, wind, effects;
        AudioClip victory, defeat;
        readonly AudioClip[] clips = new AudioClip[(int)Cue.LowFuel + 1];
        readonly float[] ready = new float[(int)Cue.LowFuel + 1];
        State previous;
        bool low;
        float intensity, bossMix, bed = 1, ambience = 1;
        public float Music { get; private set; }
        public float Effects { get; private set; }
        static string Key(string name) => (Application.isBatchMode ? "relay.test.audio." : "relay.audio.") + name;

        public void Init(GameManager owner)
        {
            game = owner;
            if (!Object.FindAnyObjectByType<AudioListener>())
                Camera.main.gameObject.AddComponent<AudioListener>();

            effects = Channel();
            result = Channel();
            score = Channel("Hearthward");
            march = Channel("March");
            siege = Channel("Siege");
            fire = Channel("Fire");
            forest = Channel("Forest");
            wind = Channel("Wind");
            victory = Load("Victory");
            defeat = Load("Defeat");
            for (int i = 0; i < clips.Length; i++) clips[i] = Load(((Cue)i).ToString());
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(Key("music"), .35f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(Key("effects"), .75f));
            Mix();

            // One DSP start keeps percussion and horns on the same beat as the melody.
            double start = AudioSettings.dspTime + .15;
            foreach (var track in new[] { score, march, siege, fire, forest, wind })
                if (track.clip) track.PlayScheduled(start);
        }

        static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            if (!clip) Debug.LogError("Missing audio clip " + name);
            return clip;
        }

        AudioSource Channel(string loop = null)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            if (loop != null)
            {
                source.loop = true;
                source.clip = Load(loop);
            }
            return source;
        }

        public void SetVolume(bool music, float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (music) Music = volume;
            else Effects = volume;
            PlayerPrefs.SetFloat(Key(music ? "music" : "effects"), volume);
            Mix();
        }

        void Mix()
        {
            score.volume = Music * bed * .76f;
            march.volume = Music * bed * intensity * .62f;
            siege.volume = Music * bed * bossMix * .56f;
            result.volume = Music;
            effects.volume = Effects;
            fire.volume = Effects * ambience * .27f;
            wind.volume = Effects * ambience * .28f;
            forest.volume = Effects * ambience * .29f;
        }

        public void Play(Cue cue)
        {
            int i = (int)cue;
            float now = Time.unscaledTime;
            if (Effects <= 0 || now < ready[i] || !clips[i]) return;
            // Shared limits apply across all units, independent of simulation speed.
            (float delay, float gain) = cue switch
            {
                Cue.Step => (.24f, .125f),
                Cue.Chop => (.19f, .43f),
                Cue.Sword => (.135f, .36f),
                Cue.Arrow => (.15f, .31f),
                Cue.Explosion => (.22f, .6f),
                Cue.Delivery => (.15f, .5f),
                Cue.LowFuel => (5f, .73f),
                Cue.BossArrival or Cue.BossDefeat => (.5f, .8f),
                _ => (.07f, .58f)
            };
            ready[i] = now + delay;
            effects.PlayOneShot(clips[i], gain);
        }

        void LateUpdate()
        {
            bool playing = game.state == State.Playing;
            bool ended = game.state == State.Victory || game.state == State.Defeat;
            if (game.state != previous)
            {
                previous = game.state;
                result.Stop();
                if (ended)
                {
                    result.clip = game.state == State.Victory ? victory : defeat;
                    if (result.clip) result.Play();
                }
                low = false;
            }
            if (game.Running && !game.hud.MenuOpen && !game.Guide.Paused)
            {
                float fuel = game.fuel / game.MaxFuel;
                if (!low && fuel <= .30f) { Play(Cue.LowFuel); low = true; }
                if (fuel > .35f) low = false;
            }
            float dt = Time.unscaledDeltaTime;
            bool boss = playing && game.Boss != null && !game.Boss.Defeated;
            float pressure = playing ? Mathf.Lerp(.35f, 1, 1 - game.remaining / game.night.seconds) : 0;
            intensity = Mathf.MoveTowards(intensity, pressure, dt);
            bossMix = Mathf.MoveTowards(bossMix, boss ? 1 : 0, dt);
            bed = Mathf.MoveTowards(bed, ended ? 0 : game.choosing ? .55f : 1, dt * 3);
            ambience = Mathf.MoveTowards(ambience, ended ? 0 : 1, dt * 2);
            Mix();
        }
    }
}
