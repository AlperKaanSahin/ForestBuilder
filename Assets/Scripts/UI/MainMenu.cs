using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private Button newGameButton;

    public void StartNewGame()
    {
        if (!newGameButton.interactable)
            return;

        newGameButton.interactable = false;
        SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
    }
}
