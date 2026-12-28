using System;
using System.Threading.Tasks;
using Palace.Net;
using UnityEngine;
using Unity.Services.Authentication;
#if PALACE_CLOUDSAVE
using Unity.Services.CloudSave;
#endif

namespace Palace
{
    // Settings > Save & ads > Delete my data: the online backup, friend records and player ID, then everything on this phone. Needs the internet.
    public static class DeleteMyData
    {
        private const string FreshKey = "palace.startfresh";

        // Anything saved between deleting and closing the game is cleared here (called first thing by PrefsMigration).
        public static void StartFresh()
        {
            if (PlayerPrefs.GetInt(FreshKey, 0) != 1) return;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // True once it's all gone. If the online part fails, this phone's progress is left alone.
        public static async Task<bool> Run()
        {
            CloudProgress.Stopped = true;
            try
            {
                while (CloudProgress.Busy) await Task.Yield();
                await NetSession.SignedIn();
                await PushNotes.Forget();
                await NetSession.ForgetCloud();
#if PALACE_CLOUDSAVE
                await CloudSaveService.Instance.Data.Player.DeleteAllAsync(new Unity.Services.CloudSave.Models.Data.Player.DeleteAllOptions());
#endif
                await AuthenticationService.Instance.DeleteAccountAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Delete] " + e.Message);
                CloudProgress.Stopped = false;
                NetSession.ResumeCloud();
                return false;
            }
            StreakReminder.Refresh(false);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt(FreshKey, 1);
            PlayerPrefs.Save();
            Debug.Log("[Delete] done");
            return true;
        }
    }
}
