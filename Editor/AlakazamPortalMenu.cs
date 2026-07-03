using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace AlakazamPortal.Editor
{
    /// <summary>
    /// Editor utilities for setting up Alakazam Portal in your scenes.
    /// </summary>
    public static class AlakazamPortalMenu
    {
        [MenuItem("AlakazamPortal/Add to Current Scene")]
        public static void AddAlakazamToScene()
        {
            // Check if already exists
            if (Object.FindObjectOfType<AlakazamController>() != null)
            {
                EditorUtility.DisplayDialog(
                    "Alakazam Portal",
                    "AlakazamController is already in this scene.",
                    "OK"
                );
                return;
            }

            // Create AlakazamController
            var alakazamGO = new GameObject("AlakazamController");
            Undo.RegisterCreatedObjectUndo(alakazamGO, "Add Alakazam Portal");
            alakazamGO.AddComponent<AlakazamController>();

            // Create ShowcaseUI
            var uiGO = new GameObject("AlakazamUI");
            Undo.RegisterCreatedObjectUndo(uiGO, "Add Alakazam UI");
            uiGO.AddComponent<Demo.ShowcaseUI>();

            // Mark scene dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            // Select the controller
            Selection.activeGameObject = alakazamGO;

            Debug.Log("[AlakazamPortal] Added to scene");

            EditorUtility.DisplayDialog(
                "Alakazam Portal",
                "Added to your scene!\n\n" +
                "Next steps:\n" +
                "1. Select 'AlakazamController' in Hierarchy\n" +
                "2. Configure your Server URL\n" +
                "3. Press Play and hit Space to start",
                "Got it!"
            );
        }

        [MenuItem("AlakazamPortal/Add AI Character to Scene")]
        public static void AddAlakazamCharacterToScene()
        {
            // Create AlakazamCharacter (AI NPC)
            var characterGO = new GameObject("AlakazamCharacter");
            Undo.RegisterCreatedObjectUndo(characterGO, "Add Alakazam Character");
            var character = characterGO.AddComponent<AlakazamPortal.AlakazamCharacter>();

            // Add an AudioSource so spoken (TTS) replies can play back
            var voice = characterGO.AddComponent<AudioSource>();
            character.voice = voice;

            // Mark scene dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            // Select the character
            Selection.activeGameObject = characterGO;

            Debug.Log("[AlakazamPortal] Added AI Character to scene");

            EditorUtility.DisplayDialog(
                "Alakazam Character (AI NPC)",
                "Added an AI Character to your scene!\n\n" +
                "Next steps:\n" +
                "1. Select 'AlakazamCharacter' in Hierarchy\n" +
                "2. Set 'Character Id' and 'World Id' from a character you created via the API\n" +
                "3. In a shipped build, assign a 'Session Token' minted by your backend\n" +
                "   (never ship a secret key — the two-token rule)\n" +
                "4. Call Say(\"...\") from your code to talk to the NPC",
                "Got it!"
            );
        }

        [MenuItem("AlakazamPortal/Documentation")]
        public static void OpenDocumentation()
        {
            Application.OpenURL("https://docs.alakazam.gg");
        }

        [MenuItem("AlakazamPortal/Support")]
        public static void OpenSupport()
        {
            Application.OpenURL("https://alakazam.gg/support");
        }
    }
}
