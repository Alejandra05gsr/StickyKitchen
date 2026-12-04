using UnityEngine;

public class OpenRecipes : MonoBehaviour
{
    [Header("Tutorial")]
    public TutorialBoard tutorial;

    public PlayerController playerController;
    public GameObject recipe;

    void Update()
    {
        OpenCloseRecipe();
    }

    public void OpenCloseRecipe()
    {
        bool allowRecipes = tutorial == null || !tutorial.IsTutorialActive || tutorial.CurrentStep >= 6;
        if (!allowRecipes) return;

        if (Input.GetKeyDown(KeyCode.R))
        {
            if (recipe.activeInHierarchy)
            {
                recipe.SetActive(false);
                playerController.enabled = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                recipe.SetActive(true);
                playerController.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                tutorial?.CompleteStep(6); // Completa paso 6 (Ver recetario)
            }
        }
    }

    public void CloseRecipe()
    {
        recipe.SetActive(false);
        playerController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}