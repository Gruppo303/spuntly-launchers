# Privacy

This applies to the Spuntly plugin for Flow Launcher and to Spuntly for Command Palette.

- **They collect nothing and send nothing over the internet.** There is no analytics, no telemetry, no account.
- **New notes** go to Spuntly through a `spuntly://` link that Windows hands to Spuntly on your PC.
- **Searching your notes** is optional. Only if you paste Spuntly's access token into the settings,
  the plugin asks Spuntly on your PC (`http://127.0.0.1:<port>`, the address cannot point anywhere else)
  for the notes that contain the words you typed. Spuntly never sends the text of a note protected by a password.
- **Settings** (port and token) are saved on your PC only: for the plugin, by Flow Launcher in its
  plugin settings folder; for the Command Palette extension, in its own app data, which Windows
  deletes when you uninstall the extension.
- **The only link that leaves your PC** is the one you choose: «Get Spuntly» opens Spuntly's page in the
  Microsoft Store with `cid=flowlauncher` or `cid=cmdpal`, so the Store can count where installs come from.

Spuntly itself has its own privacy policy: https://spuntly.com/privacy
