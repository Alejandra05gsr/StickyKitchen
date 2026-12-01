using TMPro;
using UnityEngine;
using System.Collections;

public class Score : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI pointsGameText;
    public float totalPoints;


    void Start()
    {
        StartPoints();
    }

    //Points
    void StartPoints() 
    {
        totalPoints = 0;

        UpdateUIPoints();
    }


    void UpdateUIPoints() 
    {
        pointsGameText.text = "Points: " + totalPoints;
    }


    public void AddPoints(float points)
    {
        totalPoints += points;
        UpdateUIPoints();
    }

    public void RemovePoints(float points)
    {
        totalPoints -= points;

        if (totalPoints < 0)
        {
            totalPoints = 0;
        }

        UpdateUIPoints();
    }


}
