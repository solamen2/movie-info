# movie-info frontend

The React frontend of movie-info. See the [README at the root of the repository](../README.md) for how it fits into the app.

## Linting and formatting

Linting uses [Oxlint](https://oxc.rs/docs/guide/usage/linter.html), configured in `.oxlintrc.json`:

- The rules of typescript-eslint's "strictTypeChecked" and "stylisticTypeChecked" presets, run type-aware through `oxlint-tsgolint`
- The React Hooks and React Refresh rules
- Oxlint's "correctness" category for the `typescript`, `react`, `unicorn`, `oxc`, `jsx-a11y` and `vitest` plugins

Formatting uses [Oxfmt](https://oxc.rs/docs/guide/usage/formatter.html), configured in `.oxfmtrc.json`: Prettier-compatible output at 80 columns, with sorted imports.

```sh
npm run lint          # lint
npm run format        # format every file in place
npm run format:check  # check the formatting without changing files
```
