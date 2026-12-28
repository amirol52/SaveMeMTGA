# SaveMeMTGA 5.3.0 · Windows x64 preview

Close the older app and run SaveMeMTGA.exe. The new version reuses your saved collection and cached artwork in %LOCALAPPDATA%\ArenaLibrary.

- Filter by card color, mana produced, mana value, exact printed cost, card type and set. Choose multiple colors or mana values at once.
- Combine filters with text search, rarity and copy count. Switching between gallery and table keeps the current selections. **Clear filters** resets them all.
- See the total number of matching printings and copies. The selected card now shows its mana value and set code.
- Filter data for 20,573 printings is bundled for offline use. No new network requests are required to filter. Artwork for uncached cards still loads from Scryfall.
- Export CSV continues to include the entire collection.

The unsigned build passed 30 checks under Mono with a sample collection, including filter combinations, switching views and retaining the chosen set when refreshing the list. Native Windows and live game sync remain unverified.

# SaveMeMTGA 5.2.0 · Windows x64 preview

Close 5.1.0 and launch the new SaveMeMTGA.exe. Existing collection snapshots and cached images stay in place.

- Visible cards without a cached image now request live artwork from Scryfall by exact name and set. The lookup verifies printing identity and falls back to set plus collector number for ambiguous printings. Unlisted IDs use the Arena ID endpoint.
- Explicit TLS 1.2 support for Windows HTTPS requests. The loader also tries alternate image resolutions and bundled links when available.
- Gallery and enlarged views share the persistent image cache. Decoded images are written through temporary files. Reverse faces are cached separately.
- Missing images show a reason and retry after about 45 seconds while visible. Use **Retry art** for a manual refresh.

Scryfall can see which cards you request. Ownership quantities stay local. This unsigned preview was tested under Mono using sample collection data, live image requests, scrolling and an offline restart. Native Windows behavior and game synchronization remain unverified.

# SaveMeMTGA 5.1.0 · Windows x64 preview

Arena Gallery now ships as **SaveMeMTGA**. The new executable, window title and Windows product metadata use the new name. Close the older app before launching. Existing snapshots and cached artwork stay in the ArenaLibrary folder, so no migration is required.

## Included features

- Gallery with printing-specific copy counts, zoom and 510 double-faced image pairs.
- Search, rarity and quantity filters, sortable table, always-on-top mode and CSV export.
- Local inventory checks every minute while Arena runs. Offline access to the last successful snapshot and previously cached images.
- 20,573 catalog entries with Scryfall image links.

## Known limitations

The executable is unsigned. Compilation and embedded resources were checked. The Windows interface and live Arena synchronization still need testing. Arena updates may interrupt the reader. A scan that reports fewer copies of any saved card is rejected to protect the previous snapshot. Newer cards can appear as unknown IDs.
