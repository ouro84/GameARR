# Contributing

GameARR is pre-v1 and developed by a single maintainer. Issues are welcome;
please open one before starting a pull request.

Working rules (vocabulary, branches, commits, checks before a pull request)
are in [`AGENTS.md`](AGENTS.md). The domain vocabulary is in
[`GLOSSARY.md`](GLOSSARY.md).

## Development

- .NET SDK (version pinned in `global.json`)
- Node.js and Yarn (versions pinned in `package.json` through Volta)

Build the backend with `dotnet build src/Sonarr.sln`, the frontend with
`yarn install && yarn build`.
