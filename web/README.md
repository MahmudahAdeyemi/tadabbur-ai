# Tadabbur AI – Web (React + TypeScript + Vite)

## Run locally
1. Start the API first (Rider ▶). It must be on http://localhost:5247
   (change `.env.development` if your port is different).
2. In this folder:
   ```
   npm install
   npm run dev
   ```
3. Open http://localhost:5173

## Scripts
- `npm run dev`     – start the dev server
- `npm run build`   – type-check and build for production (output in `dist/`)
- `npm run lint`    – lint the code

## Structure
```
src/
  api/          client.ts (fetch + error handling), verses.ts (verse endpoints)
  components/   VerseCard.tsx (Arabic, translation, sanitised tafsir)
  types/        quran.ts (shapes returned by the API)
  App.tsx       page: verse search + card
  index.css     styles
```

## Notes
- Arabic text is displayed exactly as received from the API.
- Tafsir HTML is sanitised with DOMPurify before it is rendered.
