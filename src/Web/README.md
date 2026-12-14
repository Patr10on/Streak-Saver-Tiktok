# Streak Saver — Web showcase

Vue 3, TypeScript, Vite, and Tailwind CSS landing page for the Streak Saver Android app.

## Local development

Requires Node.js 20+ and npm.

```bash
npm ci
npm run dev
```

## Production build

```bash
npm run build
npm run preview
```

The static output is written to `dist/`.

## Before publishing

The repository URL and GitHub Pages base path are configured for
`Patr10on/Streak-Saver-Tiktok`. Enable GitHub Pages in the repository settings to publish the site.

GitHub Actions deploys the site through `.github/workflows/web-pages.yml` after Pages is enabled
for the repository.
