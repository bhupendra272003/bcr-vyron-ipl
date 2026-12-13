# BCR's IPL

Designed by BCR Group. Offline-first browser cricket career game.

## Run locally
Open index.html for basic play. For PWA installation and service-worker caching, serve the folder over localhost/HTTPS, e.g. `python -m http.server 8000`, then visit `http://localhost:8000`.

## GitHub Pages
Settings → Pages → Deploy from branch → `main` → `/ (root)`. Expected URL: https://bhupendra272003.github.io/bcr-vyron-ipl/.

## Files
- index.html: app shell
- styles.css: responsive royal black/gold/silver UI
- app.js: career, squad validation, roster recruitment, fixture generation, match simulation, points and awards
- data/teams.json: editable 2027 retention roster seed
- manifest.json and sw.js: PWA install and offline cache
- bcr logo.png and franchise images: preserved artwork

## Limits
This first playable browser release uses simulated match outcomes; it is not a ball-by-ball licensed cricket engine. Auction and trades are simplified. Player ratings and some gameplay attributes are fictional. Local saves are device/browser-specific. The 2027 auction is scheduled for 16 December 2026; the data uses the announced retention snapshot.

Legal: Fan-made game for personal use. IPL names/logos belong to their owners.
