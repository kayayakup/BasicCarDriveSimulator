using UnityEngine;

public class StartScript : MonoBehaviour
{
    public GameObject GameManagerObject;

    public void StartTheGame()
    {
        GameManagerObject.SetActive(true);

        this.gameObject.SetActive(false);
    }
}
