# Golden fixtures

Generated from `agentcat-typescript-sdk@9b56e9e`. Do not edit by hand. Every file here outside `json/` and `api/` records
what that commit of the TypeScript SDK produces, except the files below.

`handles/strings.json`, `handles/golden.txt` and `handles/listing-fixtures.json` record the agent-facing text and the
listings of `agentcat-typescript-sdk@64610b6` (the 2.3 beta). `handles/conversation-vectors.json` holds the session ID
derivation vectors of Appendix B of the 2.3 cross-SDK changelog, which that commit passes too.

`json/stringify-vectors.json` is written by Node (v22) instead: `node tests/AgentCat.Tests/Fixtures/json/generate-stringify-vectors.mjs`.

`api/public-schema.json` is the AgentCat public API schema, fetched on 2026-11-16 with
`curl -s 'https://api.agentcat.com/v1/schema/public/?format=json' -o tests/AgentCat.Tests/Fixtures/api/public-schema.json`.
