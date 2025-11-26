using UnityEngine;
using UnityEngine.UI;

public class Card : MonoBehaviour
{
    public Image frontImage;
    public Image backImage;
    public bool isFlipped = false;
    public int cardIndex;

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

    public void ResetRotation()
    {
        transform.localRotation = Quaternion.Euler(0, 0, 0);
    }
}
