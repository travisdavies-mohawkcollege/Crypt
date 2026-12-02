using UnityEngine;
using UnityEngine.SceneManagement;

// Starts a dungeon transition when the Town portal is interacted with.
public class Portal : MonoBehaviour, IInteractable
{
    private string interactText = "Enter Portal";
    public string InteractText => interactText;

    private SceneController sceneController;
    private PlayerManager playerManager;
    private bool transitionStarted;

    
    public void Interact(PlayerController player)
    {
        if (player == null || transitionStarted) return;

        playerManager = FindAnyObjectByType<PlayerManager>();
        if (playerManager == null) return;

        sceneController = FindAnyObjectByType<SceneController>();
        if (sceneController == null) return;

        transitionStarted = true;
        playerManager.BackupPlayerState();

        PlayerAudioController playerAudio = player.GetComponent<PlayerAudioController>();
        if (playerAudio != null) playerAudio.PlayPortalEnter();

        sceneController.LoadDungeon();
        Debug.Log($"Scene controller : {sceneController}");

    }
}
