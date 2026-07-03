using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace AlakazamPortal
{
    /// <summary>
    /// Client for the Alakazam programmable-worlds REST API (https://api.alakazam.gg/v1).
    /// Create + manage worlds and characters, drive talk-to characters (say / tts / image),
    /// and mint runtime session tokens.
    ///
    /// Two credential kinds (per the two-token rule):
    ///  • A SECRET key (sk_…) creates/edits worlds and mints session tokens. SERVER/EDITOR ONLY —
    ///    never ship it in a build. Pass it, or leave null to read AlakazamAuth.GetApiKey().
    ///  • A SESSION TOKEN (short-lived, minted by your backend via MintSession) authorizes the
    ///    runtime character turns from the client. Pass it to the Character* calls.
    ///
    /// Start with an sk_test_… key — it runs a free, mocked sandbox (responses carry mock:true).
    /// Docs: https://docs.alakazam.gg
    /// </summary>
    public class AlakazamClient
    {
        public const string DefaultBaseUrl = "https://api.alakazam.gg";

        readonly string _baseUrl;
        readonly string _secretKey;

        /// <param name="secretKey">Your sk_ key. If null/empty, AlakazamAuth.GetApiKey() is used.</param>
        /// <param name="baseUrl">API base. Defaults to https://api.alakazam.gg.</param>
        public AlakazamClient(string secretKey = null, string baseUrl = null)
        {
            _secretKey = string.IsNullOrEmpty(secretKey) ? AlakazamAuth.GetApiKey() : secretKey;
            _baseUrl = (string.IsNullOrEmpty(baseUrl) ? DefaultBaseUrl : baseUrl).TrimEnd('/');
        }

        // ── Worlds (secret key) ─────────────────────────────────────────────────

        /// <summary>Generate a world from a premise and/or a seed image (URL or base64). Returns worldId, slug, cover.
        /// Optional fields are omitted from the body when empty (never sent as ""), matching the Unreal port.</summary>
        public async Task<CreateWorldResponse> CreateWorld(string premise, string name = null, string frameUrl = null, string pov = null, string frameB64 = null)
        {
            // premise is conditionally-required (a frame alone is enough), so it too is omitted when
            // empty — byte-identical to the Unreal port's SetIfNotEmpty order.
            var sb = new StringBuilder("{");
            var first = true;
            AppendField(sb, ref first, "premise", premise);
            AppendField(sb, ref first, "name", name);
            AppendField(sb, ref first, "frame_url", frameUrl);
            AppendField(sb, ref first, "frame_b64", frameB64);
            AppendField(sb, ref first, "pov", pov);
            sb.Append('}');
            var json = await Send("POST", "/v1/worlds", sb.ToString(), _secretKey);
            return JsonUtility.FromJson<CreateWorldResponse>(json);
        }

        /// <summary>Import a pre-compiled SMWorld verbatim (no recompile). Pass the world graph as a raw
        /// JSON object string; it is persisted under the `world` field. Returns worldId, slug, imported.</summary>
        public async Task<CreateWorldResponse> ImportWorld(string worldJson, string name = null, string description = null)
        {
            var sb = new StringBuilder("{\"world\":");
            sb.Append(worldJson);
            if (!string.IsNullOrEmpty(name)) { sb.Append(",\"name\":"); sb.Append(JsonString(name)); }
            if (!string.IsNullOrEmpty(description)) { sb.Append(",\"description\":"); sb.Append(JsonString(description)); }
            sb.Append('}');
            var json = await Send("POST", "/v1/worlds", sb.ToString(), _secretKey);
            return JsonUtility.FromJson<CreateWorldResponse>(json);
        }

        /// <summary>Fetch one world by id. The compiled graph is nested under `world`.</summary>
        public Task<string> GetWorld(string id) => Send("GET", $"/v1/worlds/{Uri.EscapeDataString(id)}", null, _secretKey);

        /// <summary>List your app's worlds (raw JSON: { worlds:[…], nextCursor }). Pass the prior nextCursor to page.</summary>
        public Task<string> ListWorlds(int limit = 20, string cursor = null)
        {
            var path = $"/v1/worlds?limit={limit}";
            if (!string.IsNullOrEmpty(cursor)) path += "&cursor=" + Uri.EscapeDataString(cursor);
            return Send("GET", path, null, _secretKey);
        }

        /// <summary>Fork a world (yours or a public one) into a new private world.</summary>
        public Task<string> ForkWorld(string id) => Send("POST", $"/v1/worlds/{Uri.EscapeDataString(id)}/forks", "{}", _secretKey);

        /// <summary>Edit a world's graph in natural language. Returns the updated world + a reply (raw JSON).</summary>
        public Task<string> EditWorld(string id, string instruction) =>
            Send("POST", $"/v1/worlds/{Uri.EscapeDataString(id)}/edit", JsonUtility.ToJson(new EditRequest { instruction = instruction }), _secretKey);

        /// <summary>Like a public world (increments its like counter). A publishable pk_ key is enough.</summary>
        public Task LikeWorld(string id) => Send("POST", $"/v1/worlds/{Uri.EscapeDataString(id)}/like", "{}", _secretKey);

        // ── Characters (secret key to create; session token to talk) ────────────

        /// <summary>Create a talk-to character. Authored: (name, premise|frame, authored:true). Returns id, slug.
        /// premise / frameB64 are omitted from the body when empty (never sent as "").</summary>
        public async Task<CreateCharacterResponse> CreateCharacter(string name, string premise, bool authored = true, string frameB64 = null)
        {
            var sb = new StringBuilder("{");
            var first = true;
            AppendField(sb, ref first, "name", name);
            AppendField(sb, ref first, "premise", premise);
            AppendField(sb, ref first, "frame_b64", frameB64);
            if (!first) sb.Append(',');
            sb.Append("\"authored\":").Append(authored ? "true" : "false");
            sb.Append('}');
            var json = await Send("POST", "/v1/characters", sb.ToString(), _secretKey);
            return JsonUtility.FromJson<CreateCharacterResponse>(json);
        }

        /// <summary>List your app's characters (raw JSON: { characters, nextCursor }). Pass the prior nextCursor to page.</summary>
        public Task<string> ListCharacters(int limit = 20, string cursor = null)
        {
            var path = $"/v1/characters?limit={limit}";
            if (!string.IsNullOrEmpty(cursor)) path += "&cursor=" + Uri.EscapeDataString(cursor);
            return Send("GET", path, null, _secretKey);
        }

        // ── Sessions / embed (secret key mints; runtime uses the token) ─────────

        /// <summary>Mint a short-lived session token for a world (the two-token rule). Do this on your
        /// backend in production; the token authorizes the runtime character/embed calls. ttlSeconds is
        /// clamped server-side to 60–3600 (default 300); pass 0 to omit it and take the server default.</summary>
        public async Task<SessionToken> MintSession(string worldId, string playerIdentity = null, string origin = null, int ttlSeconds = 0)
        {
            var sb = new StringBuilder("{\"worldId\":");
            sb.Append(JsonString(worldId));
            if (!string.IsNullOrEmpty(playerIdentity)) { sb.Append(",\"playerIdentity\":"); sb.Append(JsonString(playerIdentity)); }
            if (!string.IsNullOrEmpty(origin)) { sb.Append(",\"origin\":"); sb.Append(JsonString(origin)); }
            if (ttlSeconds > 0) { sb.Append(",\"ttlSeconds\":"); sb.Append(ttlSeconds); }
            sb.Append('}');
            var json = await Send("POST", "/v1/sessions/token", sb.ToString(), _secretKey);
            return JsonUtility.FromJson<SessionToken>(json);
        }

        /// <summary>Open a play session for a minted token → { worldId, reactorJwt, expiresIn, world } (raw JSON).</summary>
        public Task<string> ConnectSession(string sessionToken) =>
            Send("POST", "/v1/sessions/connect", JsonUtility.ToJson(new TokenBody { token = sessionToken }), null, sessionToken);

        /// <summary>Refresh the Reactor JWT for a live session → { reactorJwt, expiresIn, expiresAt } (raw JSON).</summary>
        public Task<string> RefreshSession(string sessionToken) =>
            Send("POST", "/v1/sessions/refresh", JsonUtility.ToJson(new TokenBody { token = sessionToken }), null, sessionToken);

        /// <summary>Bind the Reactor session id to this session (for kill / attribution). Returns 204.</summary>
        public Task TrackSession(string sessionToken, string reactorSessionId) =>
            Send("POST", "/v1/sessions/track", JsonUtility.ToJson(new TrackBody { token = sessionToken, reactorSessionId = reactorSessionId }), null, sessionToken);

        /// <summary>End the session (stops billing) → { ok, seconds } (raw JSON).</summary>
        public Task<string> EndSession(string sessionToken) =>
            Send("POST", "/v1/sessions/end", JsonUtility.ToJson(new TokenBody { token = sessionToken }), null, sessionToken);

        // ── Runtime character turns (SESSION TOKEN auth) ────────────────────────

        /// <summary>One character turn: send what the player said, get the reply + stance.</summary>
        public async Task<SayResult> CharacterSay(string characterId, string sessionToken, string text)
        {
            var body = new SayRequest { token = sessionToken, text = text };
            var json = await Send("POST", $"/v1/characters/{Uri.EscapeDataString(characterId)}/say", JsonUtility.ToJson(body), null, sessionToken);
            return JsonUtility.FromJson<SayResult>(json);
        }

        /// <summary>Synthesize the character's voice for a line. Returns raw audio/mpeg (MP3) bytes.</summary>
        public Task<byte[]> CharacterTts(string characterId, string sessionToken, string text) =>
            SendBytes("POST", $"/v1/characters/{Uri.EscapeDataString(characterId)}/tts", JsonUtility.ToJson(new TtsRequest { token = sessionToken, text = text }), sessionToken);

        /// <summary>Paint a show_image picture for the character. Returns { src, generated } (raw JSON).
        /// prompt is optional — omitted from the body when empty (never sent as "").</summary>
        public Task<string> CharacterImage(string characterId, string sessionToken, string prompt)
        {
            var sb = new StringBuilder("{\"token\":");
            sb.Append(JsonString(sessionToken));
            if (!string.IsNullOrEmpty(prompt)) { sb.Append(",\"prompt\":"); sb.Append(JsonString(prompt)); }
            sb.Append('}');
            return Send("POST", $"/v1/characters/{Uri.EscapeDataString(characterId)}/image", sb.ToString(), null, sessionToken);
        }

        // ── Usage ────────────────────────────────────────────────────────────────

        /// <summary>Today's usage vs your daily caps (raw JSON).</summary>
        public Task<string> GetUsage() => Send("GET", "/v1/usage", null, _secretKey);

        /// <summary>The durable, token-free public play page for a PUBLIC world's slug.</summary>
        public static string PublicPlayUrl(string slug) => $"https://play.alakazam.gg/?play={Uri.EscapeDataString(slug)}";

        // ── transport ────────────────────────────────────────────────────────────

        // Append a JSON "key":value pair with comma management; skips null/empty values so optional
        // fields are omitted (never sent as "").
        static void AppendField(StringBuilder sb, ref bool first, string key, string val)
        {
            if (string.IsNullOrEmpty(val)) return;
            if (!first) sb.Append(',');
            sb.Append('"').Append(key).Append("\":").Append(JsonString(val));
            first = false;
        }

        // Minimal JSON string escaper (for bodies we build by hand, e.g. ImportWorld's raw graph).
        static string JsonString(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder("\"");
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        async Task<string> Send(string method, string path, string jsonBody, string secret, string sessionToken = null)
        {
            using (var req = new UnityWebRequest(_baseUrl + path, method) { downloadHandler = new DownloadHandlerBuffer() })
            {
                if (!string.IsNullOrEmpty(jsonBody))
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                ApplyAuth(req, secret, sessionToken);
                req.SetRequestHeader("Content-Type", "application/json");
                await Await(req);
                if (req.result != UnityWebRequest.Result.Success)
                    throw new AlakazamApiException((int)req.responseCode, req.downloadHandler != null ? req.downloadHandler.text : req.error);
                return req.downloadHandler.text;
            }
        }

        async Task<byte[]> SendBytes(string method, string path, string jsonBody, string sessionToken)
        {
            using (var req = new UnityWebRequest(_baseUrl + path, method) { downloadHandler = new DownloadHandlerBuffer() })
            {
                if (!string.IsNullOrEmpty(jsonBody))
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                ApplyAuth(req, null, sessionToken);
                req.SetRequestHeader("Content-Type", "application/json");
                await Await(req);
                if (req.result != UnityWebRequest.Result.Success)
                    throw new AlakazamApiException((int)req.responseCode, req.error);
                return req.downloadHandler.data;
            }
        }

        void ApplyAuth(UnityWebRequest req, string secret, string sessionToken)
        {
            var bearer = !string.IsNullOrEmpty(sessionToken) ? sessionToken : secret;
            if (!string.IsNullOrEmpty(bearer))
                req.SetRequestHeader("Authorization", "Bearer " + bearer);
        }

        // Poll the UnityWebRequest to completion on the main thread (SendWebRequest needs the update loop).
        static async Task Await(UnityWebRequest req)
        {
            var op = req.SendWebRequest();
            while (!op.isDone)
                await Task.Yield();
        }
    }

    /// <summary>Thrown when a /v1 call returns a non-2xx status.</summary>
    public class AlakazamApiException : Exception
    {
        public int StatusCode;
        public AlakazamApiException(int status, string detail) : base($"Alakazam API {status}: {detail}") { StatusCode = status; }
    }

    // ── request/response DTOs (flat → JsonUtility-friendly) ──────────────────────
    [Serializable] class EditRequest { public string instruction; }
    [Serializable] class SayRequest { public string token; public string text; }
    [Serializable] class TtsRequest { public string token; public string text; }
    [Serializable] class TokenBody { public string token; }
    [Serializable] class TrackBody { public string token; public string reactorSessionId; }

    [Serializable] public class CreateWorldResponse { public string worldId; public string slug; public bool ok; public bool imported; public string cover; public string schemaVersion; public bool mock; }
    [Serializable] public class CreateCharacterResponse { public string id; public string slug; public string kind; public string cover; public string schemaVersion; public bool mock; }
    [Serializable] public class SessionToken { public string token; public int expiresIn; public string worldId; public string slug; public string jti; }
    [Serializable] public class SayResult { public string reply; public string stance; public string emotion; public string affect; public string action; public bool mock; }
}
