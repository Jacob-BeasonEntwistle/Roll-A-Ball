using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("Audio Source")]
    [SerializeField] private AudioSource MusicSource;
    [SerializeField] private AudioSource SFXSource;

    [Header("Clips Source")]
    public AudioClip background;        // The background music
    public AudioClip buttonClick;       // The sound for the button click

    public void PlayBackgroundMusic()
    {
        // Plays the background music when the game starts.
        MusicSource.clip = background;
        MusicSource.Play();
        MusicSource.loop = true;
    }
    public void StopBackgroundMusic()
    {
        MusicSource.Stop();
    }

    public void ButtonClickSound()
    {
        SFXSource.clip = buttonClick;
        SFXSource.Play();
        Debug.Log("Button click sound played.");
    }
}