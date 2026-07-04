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
