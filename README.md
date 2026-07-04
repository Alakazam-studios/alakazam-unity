# Alakazam Portal

Unity SDK for Alakazam — the `/v1` REST API for **Programmable Worlds & AI Characters**: create and manage
worlds and talk-to characters, mint session tokens, and drive AI-NPC turns (say / TTS / image), plus a
drop-in **Alakazam Character** component.

## Installation

Add via Package Manager → Add package from git URL:
```
https://github.com/Alakazam-studios/alakazam-unity.git
```

## Requirements

- Unity 6000.0+
- Active Alakazam key

---

## /v1 Worlds & AI Characters

The `AlakazamClient` talks to the programmable-worlds REST API (`https://api.alakazam.gg/v1`): create and
manage worlds, author talk-to characters, mint session tokens, and read usage. Every method maps 1:1 to a
`/v1` endpoint.

```csharp
using AlakazamPortal;

// Editor / server only — an sk_ secret key must never ship in a build.
var client = new AlakazamClient("sk_test_…");

// Generate a world from a premise (returns worldId, slug, cover).
var w = await client.CreateWorld("a neon rooftop at night");
Debug.Log($"created {w.worldId} — https://play.alakazam.gg/?play={w.slug}");
// Public worlds are playable, token-free, at https://play.alakazam.gg/?play=<slug>

// Author a talk-to character, then mint a short-lived runtime session token.
var c = await client.CreateCharacter("Watchman", "a jaded rooftop guard");
var session = await client.MintSession(c.id);   // do this on YOUR backend in production
```

### Drop-in AI Character (NPC)

Add one via **AlakazamPortal → Add AI Character to Scene** (it wires up an `AudioSource` for voice), or add the
**Alakazam Character** component yourself. Set `characterId` + `worldId` from a character you created above, then
talk to it — the component handles the whole `Connect → Say → auto-TTS` loop and can also show images:

```csharp
var npc = GetComponent<AlakazamCharacter>();
npc.characterId = c.id;
npc.worldId     = c.id;              // usually the same id as the character
npc.OnReply += r => Debug.Log($"{r.stance}: {r.reply}");
npc.OnError += Debug.LogError;

await npc.Say("Who goes there?");    // Connect → Say → speaks the reply through the AudioSource
await npc.ShowImage("your ID badge"); // optional: paint a picture the character "shows"
```

### The two-token rule

Two credential kinds, so a shipped game never carries a secret:

- **Secret key (`sk_…`)** — creates/edits worlds, authors characters, and mints session tokens. **Editor /
  server only**; never persist it into a build. `AlakazamClient` reads it from the ctor argument, or falls
  back to the key stored via the Setup Wizard.
- **Session token** — short-lived, minted by your backend with `MintSession`, and the only credential a
  shipped runtime needs. It authorizes the character turns (say / tts / image). In the editor and prototypes
  the `AlakazamCharacter` component will mint one for you with the stored secret key; in production, assign a
  `sessionToken` from your backend instead.

Start with an **`sk_test_…`** key: it runs a free, mocked sandbox (responses carry `mock: true`) so you can
build and test the whole flow before spending a cent.

---

## Documentation

[docs.alakazam.gg](https://docs.alakazam.gg)

## Support

[alakazam.gg/support](https://alakazam.gg/support)
