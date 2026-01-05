using UnityEngine;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        // Mainmenu (index 0) -> Tutorial (index 1)
        SceneLoader.Instance.LoadNext();
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quit Game");
    }
}
