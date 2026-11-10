using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarThunderClone
{
    internal sealed class MainMenuScript : MonoBehaviour
    {
        [SerializeField] private HangarScript hangar;

        public void StartGame() => SceneManager.LoadScene("Level");
        
        public void OpenHangar()
        {
            hangar.gameObject.SetActive(true);
            gameObject.SetActive(false);
        }

        public void ExitGame() => Application.Quit();
    }
}