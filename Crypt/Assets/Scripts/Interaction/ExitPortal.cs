using UnityEngine;
using UnityEngine.SceneManagement;

// Sends the player back to Town when the dungeon exit is interacted with.
public class ExitPortal : MonoBehaviour, IInteractable
{
    private string interactText = "Escape Dungeon";
    public string InteractText => interactText;

    private SceneController sceneController;
    private bool transitionStarted;

    
    public void Interact(PlayerController player)
    {
        if (player == null || transitionStarted) return;

        sceneController = FindAnyObjectByType<SceneController>();
        if (sceneController == null) return;

        transitionStarted = true;

        PlayerAudioController playerAudio = player.GetComponent<PlayerAudioController>();
        if (playerAudio != null) playerAudio.PlayPortalEnter();

        sceneController.LoadTown();
        Debug.Log($"Scene controller : {sceneController}");

    }
}
