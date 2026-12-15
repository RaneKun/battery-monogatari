# Privacy

This page describes the design the Probe and the app must meet (technical design, section 17). The Probe does not exist yet, so nothing here describes shipped software.

## Everything you post is public

Issues, attachments, comments, Discussions and pull requests in this repository are public and effectively permanent. GitHub, search engines and other people may keep copies or forks even after something is deleted. Only post what you are happy to see public.

## What a device report (dossier) contains

The Probe makes one JSON file. In **Public mode**, the default, it:

- **removes** battery serial numbers and unique IDs (and zeroes the matching raw buffers), computer name, user name and profile paths, system serial number and UUID, Bluetooth and HID addresses and personal device names (only the device class and the reported battery value remain), and free text inside reports;
- **shifts** every timestamp by one random offset per file, keeping the intervals. The offset is never stored;
- **keeps** what the corpus needs: language, Windows build, architecture, battery manufacturer, name, chemistry, capacities and cycle count when the battery reports them.

**Local-full** mode keeps everything, for your own use. It is never offered for upload.

## Checks before you share

1. The Probe checks its own output for every sensitive value it found and for generic patterns (drive paths, user folders, MAC-like strings, GUIDs). Any hit stops the export and says why.
2. You see a preview built from the same text that will be written.
3. Nothing is uploaded automatically. You attach the file to the issue yourself.
4. A maintainer runs the same check and reads the file before anything is committed to `samples/`.

## If something personal gets posted

Say so in the issue, or report it privately (see `SECURITY.md`). The maintainers remove the attachment or comment, and rewrite history only if the data reached `main`. GitHub may keep cached copies, and the project cannot recall those.

## Telemetry

The design has none. Nothing is sent anywhere unless you attach a file yourself.
