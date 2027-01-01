# DapperMany.Trace documentation

The DapperMany.Trace documentation site is a localized Next.js application.
It covers runtime setup, both capture modes, configuration, supported databases,
the dashboard, built-in sinks and the public API in Portuguese, English and Spanish.

## Development

```bash
npm install
npm run dev
```

Open `http://localhost:3000`.

Documentation content is maintained in
`src/lib/docs.ts`. Routes are generated for `pt-BR`, `en` and `es`.

## Validation

```bash
npm test
npm run lint
npm run build
```

The production build is exported to `out/`.

The tests assert that the package name, configuration fields, capture modes,
provider examples and localized routes remain present.

## GitHub Pages

The Next.js configuration uses `/DapperManyTrace` as the base path. Deploy the contents
of `out/` through GitHub Pages or a GitHub Actions workflow.
