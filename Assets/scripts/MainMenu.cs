using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        // Вариант 1 (по имени сцены):
        // SceneManager.LoadScene("SampleScene");

        // Вариант 2 (по BuildIndex + 1):
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void ExitGame()
    {
        Debug.Log("Выключено");
        Application.Quit();
    }
}
