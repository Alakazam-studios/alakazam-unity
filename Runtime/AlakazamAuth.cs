using UnityEngine;

namespace AlakazamPortal
{
    /// <summary>
    /// Manages Alakazam API key storage and usage tracking.
    /// </summary>
    public static class AlakazamAuth
    {
        private const string ApiKeyPref = "AlakazamPortal_ApiKey";
        private const string ConsentAnalyticsPref = "AlakazamPortal_ConsentAnalytics";
        private const string ConsentTrainingPref = "AlakazamPortal_ConsentTraining";
        private const string ConsentCloudPref = "AlakazamPortal_ConsentCloud";
        private const string SetupCompletePref = "AlakazamPortal_SetupComplete";

        #region API Key

        /// <summary>
        /// Returns true if an API key is stored.
        /// </summary>
        public static bool HasApiKey => !string.IsNullOrEmpty(GetApiKey());

        /// <summary>
        /// Returns true if first-time setup has been completed.
        /// </summary>
        public static bool IsSetupComplete
        {
            get => PlayerPrefs.GetInt(SetupCompletePref, 0) == 1;
            set => PlayerPrefs.SetInt(SetupCompletePref, value ? 1 : 0);
        }

        /// <summary>
        /// Get the stored API key.
        /// </summary>
        public static string GetApiKey()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetString(ApiKeyPref, "");
#else
            return PlayerPrefs.GetString(ApiKeyPref, "");
#endif
        }

        /// <summary>
        /// Store the API key.
        /// </summary>
        public static void SetApiKey(string apiKey)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetString(ApiKeyPref, apiKey);
#else
            PlayerPrefs.SetString(ApiKeyPref, apiKey);
            PlayerPrefs.Save();
#endif
            Debug.Log("[AlakazamAuth] API key saved");
        }

        /// <summary>
        /// Clear the stored API key.
        /// </summary>
        public static void ClearApiKey()
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.DeleteKey(ApiKeyPref);
#else
            PlayerPrefs.DeleteKey(ApiKeyPref);
            PlayerPrefs.Save();
#endif
            Debug.Log("[AlakazamAuth] API key cleared");
        }

        #endregion

        #region Consent Preferences

        public static bool ShareUsageAnalytics
        {
            get => PlayerPrefs.GetInt(ConsentAnalyticsPref, 0) == 1;
            set { PlayerPrefs.SetInt(ConsentAnalyticsPref, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ShareDataForTraining
        {
            get => PlayerPrefs.GetInt(ConsentTrainingPref, 0) == 1;
            set { PlayerPrefs.SetInt(ConsentTrainingPref, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool StoreCapturesOnline
        {
            get => PlayerPrefs.GetInt(ConsentCloudPref, 0) == 1;
            set { PlayerPrefs.SetInt(ConsentCloudPref, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Open the Alakazam account page in browser.
        /// </summary>
        public static void OpenAccountPage()
        {
            Application.OpenURL("https://play.alakazam.gg/account");
        }

        /// <summary>
        /// Open the Alakazam signup page in browser.
        /// </summary>
        public static void OpenSignupPage()
        {
            Application.OpenURL("https://play.alakazam.gg/signup");
        }

        #endregion
    }
}
