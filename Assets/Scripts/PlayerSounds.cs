using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerSounds : MonoBehaviour
{
    [Header("Clips de Som")]
    [SerializeField] private AudioClip clipPasso;
    [SerializeField] private AudioClip clipPulo;
    [SerializeField] private AudioClip clipDash;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float volumePasso = 0.5f;
    [SerializeField, Range(0f, 1f)] private float volumePulo  = 0.7f;
    [SerializeField, Range(0f, 1f)] private float volumeDash  = 0.8f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    public void PlayPasso()
    {
        if (clipPasso != null)
            audioSource.PlayOneShot(clipPasso, volumePasso);
    }

    public void PlayPulo()
    {
        if (clipPulo != null)
            audioSource.PlayOneShot(clipPulo, volumePulo);
    }

    public void PlayDash()
    {
        if (clipDash != null)
            audioSource.PlayOneShot(clipDash, volumeDash);
    }
}
