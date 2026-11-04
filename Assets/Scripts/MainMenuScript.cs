using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarThunderClone
{
    internal sealed class MainMenuScript : MonoBehaviour
    {
        public void StartGame() => SceneManager.LoadScene("Level");

        public void ExitGame() => Application.Quit();
    }
}