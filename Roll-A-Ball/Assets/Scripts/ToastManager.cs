using System.Collections;
using System.Runtime.InteropServices.WindowsRuntime;
using TMPro;
using UnityEngine;

public enum ToastType
{
    Info,
    Success,
    Warning,
    Error
}

public class ToastManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI toast;
    // Creates a coroutine owned by the ToastManager
    private Coroutine activeToast;

    // When called, text and a type can be entered
    public void ShowToast(string toastText, ToastType type = ToastType.Info)
    {
        // If there is a toast already active when the function is called, stop it before continuing
        if (activeToast != null)
        {
            StopCoroutine(activeToast);
        }

        // Determine the type/colour of the text
        switch (type)
        {
            // Any regular information is white
            case (ToastType.Info):
                toast.color = Color.white;
                break;
            // Any process success messages are shown in green
            case (ToastType.Success):
                toast.color = Color.green;
                break;
            case (ToastType.Warning):
                toast.color = Color.yellow;
                break;
            // Any errors are shown in red
            case (ToastType.Error):
                toast.color = Color.red;
                break;
        }

        // Start a coroutine where the toast becomes visible and is stored
        // in the activeToast variable (meaning activeToast != null)
        activeToast = StartCoroutine(ToastVisible(toastText));
    }

    // Takes the text and displays it for 3s before resetting it to blank (also resets the activeToast to null)
    public IEnumerator ToastVisible(string toastText)
    {
        toast.text = toastText;
        yield return new WaitForSecondsRealtime(3f);
        toast.text = "";
        activeToast = null;
    }
}
