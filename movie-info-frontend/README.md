# React + TypeScript + Vite

This template provides a minimal setup to get React working in Vite with HMR and some lint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Babel](https://babeljs.io/) (or [oxc](https://oxc.rs) when used in [rolldown-vite](https://vite.dev/guide/rolldown)) for Fast Refresh
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/) for Fast Refresh

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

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
