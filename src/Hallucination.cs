using MoreSlugcats;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HoldItTogether;

internal class Hallucination(Player body, SystemState system)
{
    private const int FadeLength = SystemState.HallucinationLeadLength;

    private const float PitchSpread = 1f / 3f;

    private readonly DisembodiedDynamicSoundLoop _voice = new(body) { VolumeGroup = 1 };

    private readonly DisembodiedDynamicSoundLoop _tinnitus = new(body) { sound = SoundID.Deaf_Sine_LOOP, VolumeGroup = 1 };

    private int _voiceCounter;

    private float _level;

    public void Update()
    {
        _level = Mathf.MoveTowards(_level, system.IsHallucinating || system.IsTransforming ? 1f - system.Dissolve : 0f, 1f / FadeLength);

        if (_level > 0f)
        {
            --_voiceCounter;

            if (_voiceCounter <= 0)
            {
                RestartVoice();
            }
        }

        _voice.Volume = _level * Config.HallucinationVolume.Value;
        _tinnitus.Volume = _level * Config.HallucinationVolume.Value;
        _voice.Update();
        _tinnitus.Update();
    }

    private void RestartVoice()
    {
        _voice.sound = SoundID.None;
        _voice.Update();

        if (ModManager.MSC)
        {
            _voice.sound = Random.value < 0.5f ? MoreSlugcatsEnums.MSCSoundID.ST_Talk1 : MoreSlugcatsEnums.MSCSoundID.ST_Talk2;
        }

        _voice.Pan = Random.Range(-1f, 1f);
        _voice.Pitch = Mathf.Pow(2f, Random.Range(-PitchSpread, PitchSpread));
        _voiceCounter = Random.Range(28, 53);
    }
}
