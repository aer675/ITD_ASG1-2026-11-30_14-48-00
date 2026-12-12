using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// Simple result object so UI scripts don't need to know about Firebase types.
/// </summary>
public class AuthResultInfo
{
    public bool Success;
    public string Message;

    public static AuthResultInfo Ok(string msg) => new AuthResultInfo { Success = true, Message = msg };
    public static AuthResultInfo Fail(string msg) => new AuthResultInfo { Success = false, Message = msg };
}

/// <summary>
/// Matches the JSON stored at users/{uid}/profile in Realtime Database.
/// </summary>
[Serializable]
public class UserProfile
{
    public string username;
    public string email;
    public long createdAt; // Unix time in milliseconds
}

/// <summary>
/// Put this on ONE GameObject in your first scene. It survives scene loads.
/// Handles Firebase startup, account registration, and turning Firebase
/// error codes into friendly messages.
/// </summary>
public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    [Header("Firebase")]
    [Tooltip("Copy this from the top of Realtime Database > Data in the Firebase console")]
    [SerializeField] private string databaseUrl = "https://itdda-asg1-default-rtdb.europe-west1.firebasedatabase.app";
    [SerializeField] private int dbTimeoutMs = 8000;

    public bool IsReady { get; private set; }
    public FirebaseUser CurrentUser => auth != null ? auth.CurrentUser : null;

    /// <summary>True when a real account is signed in. False for guests.</summary>
    public bool IsSignedIn => CurrentUser != null;

    /// <summary>Used by DatabaseManager so there is only one database connection.</summary>
    public DatabaseReference DbRoot => dbRoot;
    public int DbTimeoutMs => dbTimeoutMs;

    private FirebaseAuth auth;
    private DatabaseReference dbRoot;

    private async void Awake()
    {
        // Singleton: if another AuthManager already exists, destroy this one.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        await InitFirebase();
    }

    private async Task InitFirebase()
    {
        try
        {
            // Checks Google Play services etc. and fixes them if possible.
            DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();

            if (status == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                dbRoot = FirebaseDatabase.GetInstance(databaseUrl).RootReference;
                IsReady = true;
                Debug.Log("[Auth] Firebase ready.");
            }
            else
            {
                Debug.LogError("[Auth] Firebase dependencies not available: " + status);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Auth] Firebase init failed: " + e);
        }
    }

    // ---------------------------------------------------------------
    // REGISTER
    // ---------------------------------------------------------------
    public async Task<AuthResultInfo> RegisterAsync(string email, string password)
    {
        if (!IsReady)
            return AuthResultInfo.Fail("Still connecting to the server. Please try again in a moment.");

        // Step 1: create the account in Firebase Authentication.
        FirebaseUser user;
        try
        {
            AuthResult result = await auth.CreateUserWithEmailAndPasswordAsync(email, password);
            user = result.User;
        }
        catch (Exception e)
        {
            return AuthResultInfo.Fail(GetAuthErrorMessage(e));
        }

        // Step 2: save the player's profile in Realtime Database under their UID.
        try
        {
            // Wireframe has no username field, so use the part of the email before the "@".
            string username = email.Split('@')[0];

            var profile = new UserProfile
            {
                username = username,
                email = email,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            Task writeTask = dbRoot.Child("users").Child(user.UserId).Child("profile")
                                   .SetRawJsonValueAsync(JsonUtility.ToJson(profile));

            // Don't let a bad connection or wrong URL leave the UI stuck forever.
            Task finished = await Task.WhenAny(writeTask, Task.Delay(dbTimeoutMs));
            if (finished != writeTask)
            {
                Debug.LogError("[Auth] Profile save timed out. Check databaseUrl and rules.");
                return AuthResultInfo.Ok("Account created! We couldn't reach the database yet, but you can still play.");
            }

            await writeTask; // rethrows any error (e.g. permission denied)
        }
        catch (Exception e)
        {
            // The account exists, but the profile write failed (e.g. network dropped).
            Debug.LogError("[Auth] Profile save failed: " + e);
            return AuthResultInfo.Ok("Account created! We couldn't save your profile yet, but you can still play.");
        }

        return AuthResultInfo.Ok("Account created! Welcome!");
    }

    // ---------------------------------------------------------------
    // SIGN IN
    // ---------------------------------------------------------------
    public async Task<AuthResultInfo> SignInAsync(string email, string password)
    {
        if (!IsReady)
            return AuthResultInfo.Fail("Still connecting to the server. Please try again in a moment.");

        FirebaseUser user;
        try
        {
            AuthResult result = await auth.SignInWithEmailAndPasswordAsync(email, password);
            user = result.User;
        }
        catch (Exception e)
        {
            return AuthResultInfo.Fail(GetAuthErrorMessage(e, true));
        }

        // Fallback: if the profile failed to save at registration, create it now.
        await EnsureProfileAsync(user);

        return AuthResultInfo.Ok("Welcome back!");
    }

    public void SignOut()
    {
        if (auth != null) auth.SignOut();
    }

    // Creates users/<uid>/profile if it doesn't exist. Never blocks or fails the login.
    private async Task EnsureProfileAsync(FirebaseUser user)
    {
        try
        {
            DatabaseReference profileRef = dbRoot.Child("users").Child(user.UserId).Child("profile");

            Task<DataSnapshot> getTask = profileRef.GetValueAsync();
            Task finished = await Task.WhenAny(getTask, Task.Delay(dbTimeoutMs));
            if (finished != getTask)
            {
                Debug.LogWarning("[Auth] Profile check timed out.");
                return;
            }

            DataSnapshot snapshot = await getTask;
            if (snapshot.Exists) return; // already there

            string email = string.IsNullOrEmpty(user.Email) ? "" : user.Email;
            var profile = new UserProfile
            {
                username = email.Contains("@") ? email.Split('@')[0] : "player",
                email = email,
                createdAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            Task writeTask = profileRef.SetRawJsonValueAsync(JsonUtility.ToJson(profile));
            await Task.WhenAny(writeTask, Task.Delay(dbTimeoutMs));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Auth] Could not verify profile: " + e.Message);
        }
    }

    // ---------------------------------------------------------------
    // FRIENDLY ERROR MESSAGES
    // ---------------------------------------------------------------
    public static string GetAuthErrorMessage(Exception e, bool isSignIn = false)
    {
        // Firebase wraps errors; GetBaseException digs out the real one.
        FirebaseException fbEx = e as FirebaseException ?? e.GetBaseException() as FirebaseException;

        if (fbEx == null)
        {
            Debug.LogError("[Auth] Non-Firebase error: " + e);
            return "Something went wrong. Please try again.";
        }

        AuthError code = (AuthError)fbEx.ErrorCode;
        Debug.LogWarning("[Auth] Error code: " + code + " | " + fbEx.Message);

        // Newer Firebase projects report bad logins as a generic "internal error"
        // (code Failure) with the real reason inside the message text. Check for it first.
        string raw = fbEx.Message ?? "";
        if (raw.Contains("INVALID_LOGIN_CREDENTIALS") ||
            raw.Contains("INVALID_CREDENTIAL") ||
            raw.Contains("INVALID_PASSWORD") ||
            raw.Contains("EMAIL_NOT_FOUND"))
        {
            return "Incorrect email or password. Please try again.";
        }
        if (raw.Contains("TOO_MANY_ATTEMPTS"))
        {
            return "Too many attempts. Please wait a bit and try again.";
        }

        // The Unity SDK often hides the real reason behind a plain "Failure" code.
        // During sign-in (with the network working), that almost always means bad credentials.
        if (isSignIn && code == AuthError.Failure)
        {
            return "Incorrect email or password. Please try again.";
        }

        switch (code)
        {
            case AuthError.EmailAlreadyInUse:
                return "That email is already registered. Try signing in instead.";
            case AuthError.InvalidEmail:
                return "That doesn't look like a valid email address.";
            case AuthError.MissingEmail:
                return "Please enter your email.";
            case AuthError.WeakPassword:
                return "Password is too weak. Use at least 6 characters.";
            case AuthError.MissingPassword:
                return "Please enter a password.";
            case AuthError.NetworkRequestFailed:
                return "No internet connection. Check your network and try again.";
            case AuthError.TooManyRequests:
                return "Too many attempts. Please wait a bit and try again.";
            case AuthError.OperationNotAllowed:
                return "Email sign-up is currently disabled. Please contact the game team.";
            case AuthError.InvalidCredential:
                return "Incorrect email or password. Please try again.";
            case AuthError.WrongPassword:
                return "Incorrect password. Please try again.";
            case AuthError.UserNotFound:
                return "No account found with that email.";
            case AuthError.UserDisabled:
                return "This account has been disabled.";
            default:
                return "Something went wrong (" + code + "). Please try again.";
        }
    }
}