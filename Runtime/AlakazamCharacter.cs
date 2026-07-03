using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace AlakazamPortal
{
    /// <summary>
    /// Drop-in AI character (NPC) backed by an Alakazam talk-to character. Handles the
    /// session token + the say / tts / image turn loop.
    ///
    /// Setup: set <see cref="characterId"/> (from CreateCharacter) and <see cref="worldId"/>
    /// (usually the same id). In the EDITOR / prototypes, leave <see cref="sessionToken"/>
    /// empty and it will mint one with your stored secret key. IN A SHIPPED GAME, mint the
    /// session token on YOUR backend and assign it — never ship a secret key (the two-token rule).
    /// </summary>
    [AddComponentMenu("Alakazam/Alakazam Character (AI NPC)")]
    public class AlakazamCharacter : MonoBehaviour
    {
        [Tooltip("The character id from CreateCharacter (POST /v1/characters).")]
        public string characterId;
        [Tooltip("The world id to open a session for. For a talk-to character this MUST equal characterId — the say/tts/image routes enforce jwt.worldId == characterId. Leave empty to default to characterId.")]
        public string worldId;
        [Tooltip("A session token minted by YOUR backend. Leave empty to mint one in-editor with the stored secret key (prototyping only).")]
        public string sessionToken;
        [Tooltip("API base. Defaults to https://api.alakazam.gg.")]
        public string apiBaseUrl = AlakazamClient.DefaultBaseUrl;
        [Tooltip("If set, spoken replies play through this AudioSource (TTS).")]
        public AudioSource voice;
        [Tooltip("Speak replies aloud automatically after Say().")]
        public bool autoSpeak = true;

        /// <summary>Fired with the character's reply + stance on each turn.</summary>
        public event Action<SayResult> OnReply;
        /// <summary>Fired on any error (network / auth / quota).</summary>
        public event Action<string> OnError;

        AlakazamClient _client;

        void Awake() => _client = new AlakazamClient(baseUrl: apiBaseUrl);

        /// <summary>Ensure we have a session token (minting one with the secret key if needed).</summary>
        public async Task<bool> Connect()
        {
            if (!string.IsNullOrEmpty(sessionToken)) return true;
            try
            {
                var id = string.IsNullOrEmpty(worldId) ? characterId : worldId;
                var s = await _client.MintSession(id);
                sessionToken = s?.token;
                return !string.IsNullOrEmpty(sessionToken);
            }
            catch (Exception e) { Fail(e); return false; }
        }

        /// <summary>Send what the player said; fire OnReply with the character's response.
        /// Speaks it aloud too when autoSpeak + a voice AudioSource are set.</summary>
        public async Task<SayResult> Say(string playerText)
        {
            if (!await Connect()) return null;
            try
            {
                var result = await _client.CharacterSay(characterId, sessionToken, playerText);
                OnReply?.Invoke(result);
                if (autoSpeak && voice != null && result != null && !string.IsNullOrEmpty(result.reply))
                    await Speak(result.reply);
                return result;
            }
            catch (Exception e) { Fail(e); return null; }
        }

        /// <summary>Synthesize + play a line in the character's voice (needs a voice AudioSource).</summary>
        public async Task Speak(string line)
        {
            if (!await Connect() || voice == null) return;
            try
            {
                var mp3 = await _client.CharacterTts(characterId, sessionToken, line);
                if (mp3 == null || mp3.Length == 0) return;
                var clip = await LoadMp3(mp3);
                if (clip != null) { voice.clip = clip; voice.Play(); }
            }
            catch (Exception e) { Fail(e); }
        }

        /// <summary>Ask the character to "show" a picture. Returns the image src (data-URI or URL).</summary>
        public async Task<string> ShowImage(string prompt)
        {
            if (!await Connect()) return null;
            try
            {
                var json = await _client.CharacterImage(characterId, sessionToken, prompt);
                return JsonUtility.FromJson<ImageResult>(json)?.src;
            }
            catch (Exception e) { Fail(e); return null; }
        }

        // Decode MP3 bytes → AudioClip via a temp file (Unity decodes AudioType.MPEG from a URL).
        static async Task<AudioClip> LoadMp3(byte[] mp3)
        {
            var path = Path.Combine(Application.temporaryCachePath, $"alk_{DateTime.UtcNow.Ticks}.mp3");
            File.WriteAllBytes(path, mp3);
            using (var req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.MPEG))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                try { return req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null; }
                finally { try { File.Delete(path); } catch { } }
            }
        }

        void Fail(Exception e)
        {
            Debug.LogError($"[AlakazamCharacter] {e.Message}");
            OnError?.Invoke(e.Message);
        }

        [Serializable] class ImageResult { public string src; public bool generated; }
    }
}
