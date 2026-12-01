using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Spawns the two players and sets up the split-screen cameras.
/// </summary>
public class InitialSpawn : MonoBehaviour
{
    public GameObject prefab;

    /// <summary>
    /// Creates orange on the left and green on the right, and gives orange the first turn.
    /// </summary>
    private void Start()
    {
        var player1 = PlayerInput.Instantiate(prefab, 0, "WASD", 0, Keyboard.current);
        var player2 = PlayerInput.Instantiate(prefab, 1, "Arrows", 1, Keyboard.current);

        player1.transform.position = new Vector3(2, 0.5f, 0);
        player2.transform.position = new Vector3(-2, 0.5f, 0);

        // The player prefab keeps its camera as the second child of its parent
        Camera camera1 = player1.transform.parent.GetChild(1).GetComponent<Camera>();
        Camera camera2 = player2.transform.parent.GetChild(1).GetComponent<Camera>();

        camera1.rect = new Rect(0, 0, 0.5f, 1);
        camera2.rect = new Rect(0.5f, 0, 0.5f, 1);

        camera1.transform.position = new Vector3(-2, 10, -10);
        camera2.transform.position = new Vector3(2, 10, -10);
        Quaternion cameraRotation = Quaternion.Euler(45, 0, 0);
        camera1.transform.rotation = cameraRotation;
        camera2.transform.rotation = cameraRotation;

        var pc1 = player1.GetComponent<PlayerController>();
        var pc2 = player2.GetComponent<PlayerController>();
        pc1.SaveStartPosition();
        pc2.SaveStartPosition();

        // Only one AudioListener may be active in a scene
        camera1.GetComponent<AudioListener>().enabled = false;

        pc1.playerIndex = 0;
        pc2.playerIndex = 1;
        pc1.isMyTurn = true;
        pc2.isMyTurn = false;
    }
}
