# M14 · Future multiplayer architecture (design only)

**Status:** Design specification only — **zero networking code in v1** (strictly enforcing `spec/v3/AGENTS.md`: *"Keep all runtime features offline"* and *"Keep future multiplayer boundaries but no networking in v1"*).

## Current offline boundaries already in place

- **`ActionCommand` (`game/components/`)**: All player actions already pass through an explicit command object carrying actor ID, action name, direction, and physics frame — ready for deterministic local/remote input framing without rewriting combat logic.
- **Pure domain logic**: `Encounter`, `Requests`, `Village`, `PartyBook`, `Chronicle`, and `EndgameBook` mutate serializable dictionaries and validate every transition atomically (`decode` / `checkpoint` / rollback on failure).
- **EventBus (`game/services/event_bus.gd`)**: Signals decouple simulation (`damage_applied`, `enemy_defeated`, `skill_unlocked`, `quest_updated`, `checkpoint_loaded`) from HUD, audio, and UI rendering.
- **Strict isolation**: Story saves (`user://saves/`), practice profiles (`party_practice.json`, `village_practice.json`), and endgame records (`endgame_record.json`) are separated and validated by schema.

## Proposed post-v1 multiplayer plan (deferred)

1. **Co-op model (2–4 players, non-competitive):** Host-authoritative session in a dedicated opt-in branch (`multiplayer_v2`) so single-player stays 100% offline.
2. **State sync:** Server/host ticks `Encounter.step()` at fixed 60 Hz using `ActionCommand` packets keyed by `peer_id`. Replicate HP, position, strike serials, status timers, and active boss phase via compact deltas; keep hitstop local per actor.
3. **Quest & loot rules:** Keep each player's inventory/receipts independent (per-peer `Requests` claims) while sharing encounter clear credit. Story flags remain owned strictly by the host's save slot.
4. **Transport:** Godot `ENetMultiplayerPeer` or WebRTC relay with explicit opt-in consent, version handshake (`project.godot` version + catalog SHA-256), and zero silent telemetry or external accounts.
5. **Security & fairness:** Validate all incoming `ActionCommand` payloads server-side (rate limits, bounds, cooldowns, unlocked skills/forms). Never accept client-reported damage or inventory writes.
6. **Prerequisites:** Completed M13 Windows QA, owner sign-off, franchise IP review, and explicit authorization before adding any network dependencies or sockets.
