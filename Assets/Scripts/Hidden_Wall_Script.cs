
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Hidden_Wall_Script : MonoBehaviour
{
    [Header("Animation Settings")]
    public Animator wallAnimator;
    public string animationTriggerName = "Open";

    [Header("UI Settings")]
    public Text messageText;
    public float messageDisplayTime = 3f;

    [Header("Optional Settings")]
    public bool triggerOnce = true;
    private bool hasTriggered = false;
    private bool isShowingMessage = false;

    private void Start()
    {
        if (messageText != null)
        {
            messageText.gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering is the player
        if (other.CompareTag("Player"))
        {
            // Get the player script component
            Player_script playerScript = other.GetComponent<Player_script>();

            if (playerScript != null)
            {
                // Check if player has all keys
                if (playerScript.HasAllKeys())
                {
                    // Check if we should only trigger once
                    if (triggerOnce && hasTriggered)
                    {
                        return;
                    }

                    // Trigger the wall animation
                    if (wallAnimator != null)
                    {
                        wallAnimator.SetTrigger(animationTriggerName);
                        hasTriggered = true;
                    }
                }
                else
                {
                    // Show message to player
                    if (!isShowingMessage)
                    {
                        ShowMessage($"You need all keys to open this door! ({playerScript.GetKeysCollected()}/{playerScript.totalKeys})");
                    }
                }
            }
        }
    }

    private void ShowMessage(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
            messageText.gameObject.SetActive(true);
            StartCoroutine(HideMessageAfterDelay());
        }
    }

    private IEnumerator HideMessageAfterDelay()
    {
        isShowingMessage = true;
        yield return new WaitForSeconds(messageDisplayTime);
        if (messageText != null)
        {
            messageText.gameObject.SetActive(false);
        }
        isShowingMessage = false;
    }
}