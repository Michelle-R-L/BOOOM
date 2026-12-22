
using UnityEngine;

public class BookButton : MonoBehaviour
{
    public PageTurner pageTurner;
    public bool isForward = true;

    void OnMouseDown()
    {
        if (pageTurner == null)
        {
            Debug.LogError("PageTurner is not assigned!");
            return;
        }

        if (isForward)
        {
            pageTurner.TurnForward();
        }
        else
        {
            pageTurner.TurnBackward();
        }
    }
}
