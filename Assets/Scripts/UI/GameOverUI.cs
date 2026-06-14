using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    void Start()
    {
        var btn = FindFirstObjectByType<Button>();
        btn?.onClick.AddListener(() => SceneManager.LoadScene("SplashScreen"));
    }
}
