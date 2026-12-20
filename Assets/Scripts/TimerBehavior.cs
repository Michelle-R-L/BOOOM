using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class TimerBehavior : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;

    // Optional: hook this up to your BombManager's game-over / explode method
    public UnityEvent onTimerExpired;

    private float remainingTime = 0f;
    private bool isRunning = false;

    public int GetMinutesDigit() => Mathf.FloorToInt(remainingTime / 60f) % 10;

    void Update()
    {
        if (!isRunning) return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            UpdateDisplay();
            onTimerExpired?.Invoke();
            return;
        }

        UpdateDisplay();
    }

    // Call this from your master script (BombManager) at game start
    public void StartTimer(float startingSeconds)
    {
        remainingTime = startingSeconds;
        isRunning = true;
        UpdateDisplay();
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void AddOrSubtractTime(float seconds)
    {
        remainingTime = Mathf.Max(0f, remainingTime + seconds);
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        int minutes = Mathf.FloorToInt(remainingTime / 60f);
        int seconds = Mathf.FloorToInt(remainingTime % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }
}