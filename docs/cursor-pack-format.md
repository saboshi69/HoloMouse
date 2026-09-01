# `.holocursor` format, version 1

A `.holocursor` file is a ZIP archive with this minimum layout:

```text
manifest.json
cursor.png
cursortrail.png   # optional
```

Example manifest:

```json
{
  "formatVersion": 1,
  "name": "My cursor",
  "author": "Artist name",
  "sourceUrl": "https://example.test/source",
  "license": "CC-BY-4.0",
  "baseImage": "cursor.png",
  "trailImage": "cursortrail.png",
  "hotspotX": 0.5,
  "hotspotY": 0.5
}
```

Hotspot values are normalized from `0` to `1`. `(0,0)` is the top-left image pixel and `(0.5,0.5)` is the center.

## Import limits

- Archive file: 50 MB maximum
- Expanded entries: 100 MB maximum
- Entry count: 128 maximum
- Image dimensions: 1–4096 pixels per side
- Paths must be relative, must not contain drive prefixes, and must not contain `..`
- Only the assets named by the manifest are read

Unknown format versions fail closed. A pack's author, source, and license are descriptive metadata; users remain responsible for ensuring they can use the assets.
