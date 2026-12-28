# SaveMeMTGA 5.2.0

Browse the MTG Arena cards you own while playing or after closing the game. Each printing has its own count. Switch to the table to sort, or export your full inventory as CSV.

[Download SaveMeMTGA.exe](https://github.com/amirol52/SaveMeMTGA/releases/download/v5.2.0/SaveMeMTGA.exe) · [Release notes](RELEASE_NOTES.md) · [Checksums](SHA256SUMS.txt)

## Screenshots

[Open the interactive gallery](https://amirol52.github.io/SaveMeMTGA/) or select an image below to see it at full size. These examples use a sample collection in SaveMeMTGA 5.2 under Mono.

[![Gallery with the number of owned copies on each printing](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/gallery.png)](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/gallery.png)

| Sortable collection table | Enlarged card view |
| --- | --- |
| [![Table with quantities, sets and Arena IDs](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/table.png)](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/table.png) | [![Affectionate Indrik in the card viewer](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/detail.png)](https://raw.githubusercontent.com/amirol52/SaveMeMTGA/main/detail.png) |

## First sync

1. Use Windows 10 or 11 x64 with .NET Framework 4.8. Close older versions of Arena Gallery or Arena Library.
2. Sign into Arena and open **Decks → Collection**. Launch SaveMeMTGA.exe as a normal user.
3. Click **Sync now** or wait one minute. Check several quantities against Arena before relying on the saved collection.
4. Double-click a card to enlarge it. Use **Flip card** for a second face when available. **Files** opens the local data folder.

## Image loading

Keep your existing `%LOCALAPPDATA%\ArenaLibrary\Images` folder. The gallery reuses valid JPEGs there even after you close the app or go offline. New images are saved as you scroll. A damaged cache file is replaced after a valid image downloads. Zoom uses the same cache, with a separate file for each reverse face.

If the connection fails, the tile shows a short error such as TrustFailure or HTTP 403. Check connectivity to api.scryfall.com and cards.scryfall.io. Click **Retry art** to retry missing images without clearing the cache. For a trust error, check the Windows clock and certificate updates. Leave certificate validation on.

## Privacy and limitations

The bundled third-party reader inspects Arena process memory and temporarily serves local HTTP endpoints accessible to other local programs. Review Arena rules before use. The app saves one snapshot per Windows user in `%LOCALAPPDATA%\ArenaLibrary\Owned.json`. Back it up before switching accounts. Cached images live in the Images subfolder.

For uncached cards in view, the app asks Scryfall for the exact card name and set. Scryfall can see your IP address, the requested names, set codes, printing identifiers and image URLs. SaveMeMTGA does not send ownership counts to Scryfall. Uncached art needs internet access.

## Build

Download [resources.zip](https://github.com/amirol52/SaveMeMTGA/releases/download/v5.2.0/resources.zip) and extract it beside build.cmd. Run build.cmd from a Visual Studio 2022 Developer Command Prompt with the .NET Framework 4.8 targeting pack installed. The resources directory includes all embedded inputs.

## Credits

- [mtga-tracker-daemon 1.0.12.0](https://github.com/frcaton/mtga-tracker-daemon/releases/tag/1.0.12.0) by frcaton. The unmodified Windows archive, corresponding source and GPLv3 license are under resources.
- [Scryfall bulk data](https://scryfall.com/docs/api/bulk-data) supplies the card catalog and image links. Artwork is fetched on demand.
- SaveMeMTGA is unofficial Fan Content permitted under the Fan Content Policy. Not approved/endorsed by Wizards. Portions of the materials used are property of Wizards of the Coast. © Wizards of the Coast LLC.
