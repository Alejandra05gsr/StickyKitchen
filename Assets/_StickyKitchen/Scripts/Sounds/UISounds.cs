using UnityEngine;

public class UISounds : MonoBehaviour
{
    public AudioSource buttonSound;
    public AudioSource bookSound;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void PlayButtonSound()
    {
        if (buttonSound != null)
        {
            buttonSound.Play();
        }
    }

    public void PlayBookSound()
    {
        if (bookSound != null)
        {
            bookSound.Play();
        }
    }

}
