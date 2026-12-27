using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using UnityEngine;
using System.Threading;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UIElements;


// If statement to add extra dependencies related to the current build platform
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

public class LoginManager : MonoBehaviour
{
    public Action PlayerSignedIn;

    // Stores server-side authentication token received from Google Play Games
    private string GooglePlayGamesToken;

    [SerializeField] private ToastManager toastManager;
    [SerializeField] private MenuManager menuManager;

    [SerializeField] private GameObject SignOutBtn;
    [SerializeField] private GameObject UnityUnlink;
    [SerializeField] private GameObject GooglePlayGamesUnlink;

    private async void Awake()
    {
#if UNITY_ANDROID
        PlayGamesPlatform.DebugLogEnabled = true;
        // Initialise PlayGamesPlatform
        PlayGamesPlatform.Activate();
        LoginGooglePlayGames();
#endif

        // Initialise the services
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            Debug.Log("Services Initializing");
            await UnityServices.InitializeAsync();
        }

        // Subscribe to the sign-in event
        PlayerAccountService.Instance.SignedIn += SignInOrLinkWithUnity;

        // If the player is already signed in, refresh the accounts
        if (AuthenticationService.Instance.IsSignedIn)
        {
            Debug.Log($"Already signed in. Player ID: {AuthenticationService.Instance.PlayerId}");
            AccountUIRefresh();
            return;
        }

        // Check for a token
        if (!AuthenticationService.Instance.SessionTokenExists)
        {
            Debug.Log("Session token not found");
            AccountUIRefresh();
            return;
        }
        // If there is a session token, that means the player is a returning player and therefore can be signed in
        Debug.Log("Returning player signing in...");
        await SignInAnonymouslyAsync();
        AccountUIRefresh();
    }

    // Sign-in entry points
    public async void StartAnonymousSignIn()
    {
        await SignInAnonymouslyAsync();
        AccountUIRefresh();
    }
    public async void StartUnitySignInAsync()
    {
        if (PlayerAccountService.Instance.IsSignedIn)
        {
            SignInOrLinkWithUnity();
            return;
        }

        try
        {
            await PlayerAccountService.Instance.StartSignInAsync();
        }
        catch (RequestFailedException ex)
        {
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't sign in with Unity. Please try again.", ToastType.Error);
        }
    }
#if UNITY_ANDROID
    public async void StartSignInWithGooglePlayGames()
    {
        // First verifies the player's authentication status with Google Play Games
        // If it doesn't work, it tries the authentication process again
        if (!PlayGamesPlatform.Instance.IsAuthenticated())
        {
            Debug.LogWarning("Not yet authenticated with Google Play Games -- attempting login again");
            LoginGooglePlayGames();
            return;
        }

        await SignInOrLinkWithGooglePlayGames();
    }
#endif

    // Sign-in Flows, grouped by provider (anonymous, Unity, Google Play Games)
    private async Task SignInAnonymouslyAsync()
    {
        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log("Sign-in anonymously succeeded!");

            // Getting the playerID
            Debug.Log($"Player ID: {AuthenticationService.Instance.PlayerId}");

            NotifyPlayerSignedIn();
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Sign-in failed. Check your connection and try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Sign-in failed. Check your connection and try again.", ToastType.Error);
        }
    }

    private async void SignInOrLinkWithUnity()
    {
        try
        {
            // Player is not yet authenticated (new player), sign up with Unity
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                Debug.Log("Signing up with Unity Player Account...");
                await AuthenticationService.Instance.SignInWithUnityAsync(PlayerAccountService.Instance.AccessToken);

                Debug.Log("Successfully signed up with Unity Player Account!");

                NotifyPlayerSignedIn();
                AccountUIRefresh();
                return;
            }

            // Player is authenticated, but does not yet have a Unity ID linked, so link with Unity
            if (!HasUnityID())
            {
                Debug.Log("Linking anonymous account to Unity...");
                await LinkWithUnityAsync(PlayerAccountService.Instance.AccessToken);
                Debug.Log("Successfully linked anonymous account!");
                AccountUIRefresh();
                return;
            }

            // Player has authentication and a Unity ID
            Debug.Log("Player is already signed in to their Unity Player Account");
        }
        catch (RequestFailedException ex)
        {
            Debug.Log(ex);
            toastManager.ShowToast("Couldn't sign in with Unity. Please try again.", ToastType.Error);
        }
    }
    private bool HasUnityID()
    {
        return AuthenticationService.Instance.PlayerInfo.GetUnityId() != null;
    }

    private async Task LinkWithUnityAsync(string accessToken)
    {
        try
        {
            await AuthenticationService.Instance.LinkWithUnityAsync(accessToken);

            Debug.Log("Link is successful.");

            NotifyPlayerSignedIn();
            AccountUIRefresh();
        }
        catch (AuthenticationException ex) when (ex.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
        {
            // Prompt the player with an error message.
            Debug.LogError("This user is already linked with another account. Log in instead.");
            toastManager.ShowToast("This Unity account is already linked to another player.", ToastType.Warning);
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't link your Unity account. Please try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't link your Unity account. Please try again.", ToastType.Error);
        }
    }

#if UNITY_ANDROID
    public void LoginGooglePlayGames()
    {
        // Initiate the authentication flow with Google Play Games
        PlayGamesPlatform.Instance.Authenticate((status) =>
        {
            // Once successful it requests the access token credential we need for Unity's authentication service
            if (status == SignInStatus.Success)
            {
                Debug.Log("Login with Google Play Games successful.");

                PlayGamesPlatform.Instance.RequestServerSideAccess(true, code =>
                {
                    Debug.Log("Authorisation code: " + code);
                    GooglePlayGamesToken = code;
                });
            }
            else
            {
                Debug.Log($"Google Play Games login unsuccessful, status {status}");
            }
        });
    }

    // Determines if its an existing player or a new player who wants to connect their Google account
    public async Task SignInOrLinkWithGooglePlayGames()
    {
        if (string.IsNullOrEmpty(GooglePlayGamesToken))
        {
            Debug.LogWarning("Authorisation code is null or empty!");
            toastManager.ShowToast("Couldn't get a Google Play Games sign-in token. Please try again.", ToastType.Warning);
            return;
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await SignInWithGooglePlayGamesAsync(GooglePlayGamesToken);
        }
        else
        {
            await LinkWithGooglePlayGamesAsync(GooglePlayGamesToken);
        }
    }
    private bool HasGooglePlayGamesID()
    {
        return AuthenticationService.Instance.PlayerInfo.GetGooglePlayGamesId() != null;
    }

    // Takes the Google Play Games token and hands it to Unity's authentication service to create an account with them
    private async Task SignInWithGooglePlayGamesAsync(string authCode)
    {
        try
        {
            await AuthenticationService.Instance.SignInWithGooglePlayGamesAsync(authCode);

            Debug.Log("SignIn is successful.");

            NotifyPlayerSignedIn();
            AccountUIRefresh();
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't sign in with Google Play Games. Please try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't sign in with Google Play Games. Please try again.", ToastType.Error);
        }
    }

    // For existing players, this method connects their Google account to their existing game profile
    private async Task LinkWithGooglePlayGamesAsync(string authCode)
    {
        try
        {
            await AuthenticationService.Instance.LinkWithGooglePlayGamesAsync(authCode);

            Debug.Log("Link is successful.");

            NotifyPlayerSignedIn();
            AccountUIRefresh();
        }
        // This error catch handles when someone tries to link to an account that's already liked to another google account
        catch (AuthenticationException ex) when (ex.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
        {
            // Prompt the player with an error message
            Debug.LogWarning("This user is already linked with another account. Log in instead.");
            toastManager.ShowToast("This Google Play Games account is already linked to another player.", ToastType.Warning);
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't link your Google Play Games account. Please try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't link your Google Play Games account. Please try again.", ToastType.Error);
        }
    }
#endif

    public async void UnlinkUnity()
    {
        try
        {
            Debug.Log("Unlinking Unity Player Account...");

            await AuthenticationService.Instance.UnlinkUnityAsync();

            AccountUIRefresh();
            toastManager.ShowToast("Unity account successfully unlinked!", ToastType.Success);
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't unlink the account. Please try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't unlink the account. Please try again.", ToastType.Error);
        }
    }
    public async void UnlinkGooglePlayGames()
    {
        try
        {
            Debug.Log("Unlinking Google Play Games Account...");

            await AuthenticationService.Instance.UnlinkGooglePlayGamesAsync();

            AccountUIRefresh();
            toastManager.ShowToast("Google Play Games account successfully unlinked!", ToastType.Success);
        }
        catch (AuthenticationException ex)
        {
            // Compare error code to AuthenticationErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't unlink the account. Please try again.", ToastType.Error);
        }
        catch (RequestFailedException ex)
        {
            // Compare error code to CommonErrorCodes
            // Notify the player with the proper error message
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't unlink the account. Please try again.", ToastType.Error);
        }
    }

    // Account actions
    public void SignOut()
    {
        Debug.Log("Signing out...");

        AuthenticationService.Instance.SignOut();
        PlayerAccountService.Instance.SignOut();

        AccountUIRefresh();
        toastManager.ShowToast("Successfully signed out.", ToastType.Success);
    }
    public void ClearSessionToken()
    {
        Debug.Log("Clearing session token...");

        AuthenticationService.Instance.ClearSessionToken();
    }
    public async void DeleteAccount()
    {
        try
        {
            Debug.Log("Deleting account...");

            await AuthenticationService.Instance.DeleteAccountAsync();

            PlayerPrefsManager.DeleteData();

            toastManager.ShowToast("Account successfully deleted.", ToastType.Success);

            menuManager.CloseAll();
            AccountUIRefresh();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            toastManager.ShowToast("Couldn't delete your account. Please try again.", ToastType.Error);
        }
    }

    // Shared helpers
    private void NotifyPlayerSignedIn()
    {
        PlayerSignedIn?.Invoke();
    }
    private void AccountUIRefresh()
    {
        if (AuthenticationService.Instance.IsSignedIn)
        {
            SignOutBtn.SetActive(true);
            UnityUnlink.SetActive(HasUnityID());

            // Prevents non-Android builds from calling this bool
            #if UNITY_ANDROID
                GooglePlayGamesUnlink.SetActive(HasGooglePlayGamesID());

            #else
                GooglePlayGamesUnlink.SetActive(false);
            #endif
        }
        else
        {
            SignOutBtn.SetActive(false);
            UnityUnlink.SetActive(false);
            GooglePlayGamesUnlink.SetActive(false);
        }
    }
}
