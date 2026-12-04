using UnityEngine;

[CreateAssetMenu(menuName = "HeartVillage/Audio Settings")]
public sealed class GameAudioSettings : ScriptableObject
{
    public AudioClip startMusic;
    public AudioClip villageMusic;
    public AudioClip dietMusic;
    public AudioClip exerciseMusic;
    public AudioClip foodAdded;
    public AudioClip smallSuccess;
    public AudioClip bigSuccess;

    [Range(0f, 1f)] public float musicVolume = 0.35f;
    [Range(0f, 1f)] public float effectsVolume = 0.8f;
}
