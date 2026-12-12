using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

// ---------------------------------------------------------------
// Data classes matching the JSON in Realtime Database
// ---------------------------------------------------------------
[Serializable]
public class RecipeData
{
    public string id;          // filled in from the database key, e.g. "kopi_c"
    public string name;
    public int kopi;
    public int milk;
    public int sugar;
    public string imageTarget;
}

[Serializable]
public class CollectedEntry { public long collectedAt; }

[Serializable]
public class VoucherClaimEntry { public long claimedAt; }

public class DbResultInfo
{
    public bool Success;
    public string Message;

    public static DbResultInfo Ok(string msg) => new DbResultInfo { Success = true, Message = msg };
    public static DbResultInfo Fail(string msg) => new DbResultInfo { Success = false, Message = msg };
}

/// <summary>
/// Everything the game needs from the database, as simple calls.
/// Nothing to put in a scene: just call DatabaseManager.SomeMethod() from any script.
/// Requires AuthManager to exist (it lives in the first scene).
///
/// Database layout used:
///   recipes/{id}                      -> name, kopi, milk, sugar, imageTarget
///   vouchers/{id}                     -> title, description, stock, claimed
///   users/{uid}/collection/{recipeId} -> collectedAt
///   users/{uid}/vouchers/{voucherId}  -> claimedAt
/// </summary>
public static class DatabaseManager
{
    private const string OfflineMessage = "Couldn't reach the server. Check your connection and try again.";
    private const string GuestMessage = "Sign in to save your progress.";

    private static bool Ready => AuthManager.Instance != null && AuthManager.Instance.IsReady;
    private static bool SignedIn => AuthManager.Instance != null && AuthManager.Instance.IsSignedIn;
    private static DatabaseReference Root => AuthManager.Instance.DbRoot;
    private static string Uid => AuthManager.Instance.CurrentUser.UserId;

    // Waits for a database task, but gives up after the timeout so the game never freezes.
    private static async Task<bool> FinishesInTime(Task task)
    {
        Task finished = await Task.WhenAny(task, Task.Delay(AuthManager.Instance.DbTimeoutMs));
        if (finished != task)
        {
            Debug.LogWarning("[DB] Request timed out.");
            return false;
        }
        await task; // rethrows any Firebase error
        return true;
    }

    private static long ToLong(object value)
    {
        return value == null ? 0 : Convert.ToInt64(value);
    }

    // ---------------------------------------------------------------
    // LOAD RECIPES (works for guests too). Returns null if it failed.
    // ---------------------------------------------------------------
    public static async Task<List<RecipeData>> LoadRecipesAsync()
    {
        if (!Ready) return null;
        try
        {
            Task<DataSnapshot> task = Root.Child("recipes").GetValueAsync();
            if (!await FinishesInTime(task)) return null;

            var list = new List<RecipeData>();
            foreach (DataSnapshot child in task.Result.Children)
            {
                RecipeData recipe = JsonUtility.FromJson<RecipeData>(child.GetRawJsonValue());
                recipe.id = child.Key;
                list.Add(recipe);
            }
            return list;
        }
        catch (Exception e)
        {
            Debug.LogError("[DB] Load recipes failed: " + e.Message);
            return null;
        }
    }

    // ---------------------------------------------------------------
    // LOAD COLLECTION: ids of the drinks this player has collected.
    // Empty for guests. Returns null if it failed.
    // ---------------------------------------------------------------
    public static async Task<HashSet<string>> LoadCollectionAsync()
    {
        var collected = new HashSet<string>();
        if (!Ready || !SignedIn) return collected;
        try
        {
            Task<DataSnapshot> task = Root.Child("users").Child(Uid).Child("collection").GetValueAsync();
            if (!await FinishesInTime(task)) return null;

            foreach (DataSnapshot child in task.Result.Children)
                collected.Add(child.Key);
            return collected;
        }
        catch (Exception e)
        {
            Debug.LogError("[DB] Load collection failed: " + e.Message);
            return null;
        }
    }

    // ---------------------------------------------------------------
    // SAVE A COLLECTED DRINK, e.g. SaveCollectedAsync("kopi_c")
    // ---------------------------------------------------------------
    public static async Task<DbResultInfo> SaveCollectedAsync(string recipeId)
    {
        if (!Ready) return DbResultInfo.Fail("Still connecting to the server. Please try again in a moment.");
        if (!SignedIn) return DbResultInfo.Fail(GuestMessage);

        try
        {
            DatabaseReference entryRef = Root.Child("users").Child(Uid).Child("collection").Child(recipeId);

            // Don't overwrite the original date if the drink was already collected.
            Task<DataSnapshot> existing = entryRef.GetValueAsync();
            if (!await FinishesInTime(existing)) return DbResultInfo.Fail(OfflineMessage);
            if (existing.Result.Exists) return DbResultInfo.Ok("Already collected.");

            var entry = new CollectedEntry { collectedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
            Task write = entryRef.SetRawJsonValueAsync(JsonUtility.ToJson(entry));
            if (!await FinishesInTime(write)) return DbResultInfo.Fail(OfflineMessage);

            return DbResultInfo.Ok("Collected!");
        }
        catch (Exception e)
        {
            Debug.LogError("[DB] Save collected failed: " + e.Message);
            return DbResultInfo.Fail("Couldn't save right now. Please try again.");
        }
    }

    // ---------------------------------------------------------------
    // CLAIM A VOUCHER, e.g. ClaimVoucherAsync("voucher_free_kopi")
    // ---------------------------------------------------------------
    public static async Task<DbResultInfo> ClaimVoucherAsync(string voucherId)
    {
        if (!Ready) return DbResultInfo.Fail("Still connecting to the server. Please try again in a moment.");
        if (!SignedIn) return DbResultInfo.Fail(GuestMessage);

        try
        {
            DatabaseReference userVoucherRef = Root.Child("users").Child(Uid).Child("vouchers").Child(voucherId);

            // 1) Already claimed by this player?
            Task<DataSnapshot> mine = userVoucherRef.GetValueAsync();
            if (!await FinishesInTime(mine)) return DbResultInfo.Fail(OfflineMessage);
            if (mine.Result.Exists) return DbResultInfo.Ok("You've already claimed this voucher.");

            // 2) Is there stock left?
            DatabaseReference voucherRef = Root.Child("vouchers").Child(voucherId);
            Task<DataSnapshot> voucherTask = voucherRef.GetValueAsync();
            if (!await FinishesInTime(voucherTask)) return DbResultInfo.Fail(OfflineMessage);

            DataSnapshot voucher = voucherTask.Result;
            if (!voucher.Exists) return DbResultInfo.Fail("This voucher isn't available.");
            if (ToLong(voucher.Child("claimed").Value) >= ToLong(voucher.Child("stock").Value))
                return DbResultInfo.Fail("Sorry, this voucher is fully claimed.");

            // 3) Add one to the claimed counter (a transaction, so two players can't clash).
            Task<DataSnapshot> counter = voucherRef.Child("claimed").RunTransaction(data =>
            {
                data.Value = ToLong(data.Value) + 1;
                return TransactionResult.Success(data);
            });
            if (!await FinishesInTime(counter)) return DbResultInfo.Fail(OfflineMessage);

            // 4) Record it against this player.
            var claim = new VoucherClaimEntry { claimedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
            Task write = userVoucherRef.SetRawJsonValueAsync(JsonUtility.ToJson(claim));
            if (!await FinishesInTime(write)) return DbResultInfo.Fail(OfflineMessage);

            return DbResultInfo.Ok("Voucher claimed!");
        }
        catch (Exception e)
        {
            Debug.LogError("[DB] Claim voucher failed: " + e.Message);
            return DbResultInfo.Fail("Couldn't claim the voucher right now. Please try again.");
        }
    }
}
