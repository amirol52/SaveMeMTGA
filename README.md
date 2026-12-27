# SaveMeMTGA

Browse the MTG Arena cards you own while playing or after closing the game. Each printing has its own count. Switch to the table to sort, or export your full inventory as CSV.

[Download SaveMeMTGA.exe](https://github.com/amirol52/SaveMeMTGA/releases/download/v5.1.0/SaveMeMTGA.exe) · [Release notes](RELEASE_NOTES.md) · [Checksums](SHA256SUMS.txt)

## First sync

1. Use Windows 10 or 11 x64 with .NET Framework 4.8. Close older versions of Arena Gallery or Arena Library.
2. Sign into Arena and open **Decks → Collection**. Launch SaveMeMTGA.exe as a normal user.
3. Click **Sync now** or wait one minute. Check several quantities against Arena before relying on the saved collection.
4. Double-click a card to enlarge it. Use **Flip card** for a second face when available. **Files** opens the local data folder.

## Privacy and limitations

The bundled third-party reader inspects Arena process memory and temporarily serves local HTTP endpoints accessible to other local programs. Review Arena rules before use. The app saves one snapshot per Windows user in `%LOCALAPPDATA%\ArenaLibrary\Owned.json`. Back it up before switching accounts. Cached images live in the Images subfolder.

Scryfall receives requests for visible card images, including your IP address and the image identifiers. SaveMeMTGA does not send ownership counts to Scryfall. Uncached art needs internet access.

## Build

Download [resources.zip](https://github.com/amirol52/SaveMeMTGA/releases/download/v5.1.0/resources.zip) and extract it beside build.cmd. Run build.cmd from a Visual Studio 2022 Developer Command Prompt with the .NET Framework 4.8 targeting pack installed. The resources directory includes all embedded inputs.

## Credits

- [mtga-tracker-daemon 1.0.12.0](https://github.com/frcaton/mtga-tracker-daemon/releases/tag/1.0.12.0) by frcaton. The unmodified Windows archive, corresponding source and GPLv3 license are under resources.
- [Scryfall bulk data](https://scryfall.com/docs/api/bulk-data) supplies the card catalog and image links. Artwork is fetched on demand.
- SaveMeMTGA is unofficial Fan Content permitted under the Fan Content Policy. Not approved/endorsed by Wizards. Portions of the materials used are property of Wizards of the Coast. © Wizards of the Coast LLC.
