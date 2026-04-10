# ADR-0005: Conversation foundation before live chat

## Status
Accepted

## Context
The repository needs AI chat support, but live provider requests, tool calling, OCR, and document parsing are not ready yet.

Jumping straight to live chat would mix unstable orchestration with missing core models.

## Decision
Introduce a conversation foundation first:
- `ChatSession`, `ChatMessage`, `ChatAttachment`
- `ModelProfile` and `ModelCapabilities`
- `TimeContext`
- `TokenEstimate`
- `PromptContextBuilder`
- `ConversationTurnRequest` / `ConversationTurnResult` / `ConversationContextSnapshot`
- `InMemoryChatSessionStore`

Live AI sending remains intentionally unimplemented until this foundation is stable.

## Consequences

Pros:
- Explicit chat domain model before provider coupling.
- Clear handoff point for future orchestration work.
- UI can already show mode, context, attachments, and state.
- Lower risk of rewriting core chat primitives later.

Cons:
- Some chat UI is foundation-only and not yet functional end to end.
- Temporary in-memory storage will need replacement or extension later.

## Alternatives Considered

### Option 1
Implement provider requests first and model the domain later.

Why not chosen:
- Encourages stringly-typed orchestration and fragile UI state.

### Option 2
Wait until every downstream feature is ready before adding chat models.

Why not chosen:
- Slows down integration of the UI and orchestration layers.
