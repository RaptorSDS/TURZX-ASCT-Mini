# Language files

These editable UTF-8 `key=value` catalogs follow the same simple idea as Star Citizen's
`Data\Localization\<lang>\global.ini`.

| File | Language |
| --- | --- |
| `en.ini` | English (also the final fallback) |
| `de.ini` | Deutsch (original UI strings) |
| `ru.ini` | Русский |

- Edit values only; keep the keys and `{0}` placeholders identical to `en.ini`.
- `#` or `;` at the start of a line is a comment. Use `\n` for a line break and `\\` for a literal backslash.
- Files here are embedded and copied to `locales\` next to the executable. The copy next to the EXE wins, so
  you can edit it without rebuilding; restart the app to reload.
- To add a language, copy `en.ini` to `<two-letter-code>.ini`, translate the values and set
  `locale.name` to the native language name. No source change is needed; the tray menu discovers the file.
- Missing keys, languages or files fall back to English; an unknown telemetry value stays as the game sent it.

Full format, fallback, menu and contribution notes: [`docs/LOCALIZATION.md`](../docs/LOCALIZATION.md).
Please keep the project's license and Required Notice unchanged.
