using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Represents a single card in memory game; handles card flipping and state.
/// Follows SRP and encapsulation.
/// </summary>
public class Card : MonoBehaviour
{
    public Image frontImage;     // Card front image component
    public Image backImage;      // Card back image component
    public bool isFlipped = false; // Flip status of card
    public int cardIndex;        // Index/unique identifier for card

    /// <summary>
    /// Flips the card using LeanTween animation and updates its state.
    /// Single Responsibility: Only flipping logic handled here.
    /// </summary>
    public void Flip()
    {
        LeanTween.rotateY(gameObject, 90f, 0.15f).setOnComplete(() =>
        {
            isFlipped = !isFlipped;
            frontImage.enabled = isFlipped;
            backImage.enabled = !isFlipped;
            LeanTween.rotateY(gameObject, 0f, 0.15f);
        });
    }

    /// <summary>
    /// Resets card rotation to default. SRP: Only rotation reset logic.
    /// </summary>
    public void ResetRotation()
    {
        transform.localRotation = Quaternion.Euler(0, 0, 0);
    }
}
