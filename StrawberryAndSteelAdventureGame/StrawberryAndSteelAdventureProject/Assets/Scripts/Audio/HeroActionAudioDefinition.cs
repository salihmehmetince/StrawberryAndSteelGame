using System;
using UnityEngine;

[Serializable]
public class HeroStateAudioEntry
{
    [SerializeField] private HeroActionState state;
    [SerializeField] private AudioClip clip;
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f;

    public HeroActionState State => state;
    public AudioClip Clip => clip;
    public float Volume => volume;
}

[CreateAssetMenu(
    fileName = "HeroActionAudioDefinition",
    menuName = "Strawberry And Steel/Audio/Hero Action Audio Definition"
)]
public class HeroActionAudioDefinition : ScriptableObject
{
    [SerializeField] private HeroStateAudioEntry[] stateSounds =
        Array.Empty<HeroStateAudioEntry>();

    public bool TryGetSound(
        HeroActionState state,
        out AudioClip clip,
        out float volume)
    {
        if (stateSounds != null)
        {
            for (int i = 0; i < stateSounds.Length; i++)
            {
                HeroStateAudioEntry entry = stateSounds[i];
                if (entry == null || entry.State != state)
                    continue;

                clip = entry.Clip;
                volume = Mathf.Clamp01(entry.Volume);
                return clip != null;
            }
        }

        clip = null;
        volume = 0f;
        return false;
    }
}
