# OpenCampfire.App

`OpenCampfire.App` is the long-running desktop host. It composes
`OpenCampfire.Core`, `OpenCampfire.WebApp`, `OpenCampfire.ControlApi`, and
`OpenCampfire.Output`,
holds the per-user single-instance lock, and hosts the local control API at
`http://127.0.0.1:46150`.

The browser UI is available at `http://opencampfire.localhost:46150`. The
terminal client in `OpenCampfire.CLI` sends commands to the same API; it does
not create another Core instance.

Run the app host with:

```text
dotnet run --project src/OpenCampfire.App
```

The host makes an initial Discord connection attempt but stays available if
Discord is unavailable. Use the API or terminal client's `start` command to
retry. Configuration is read by the host from `appsettings.json` and standard
.NET configuration providers.

## Linux packaging and installation

On Linux x64 and ARM64, a maintainer can build a self-contained package from
the repository root:

```bash
bash packaging/linux/package.sh
```

This creates `artifacts/opencampfire-linux-x64.tar.gz` or
`artifacts/opencampfire-linux-arm64.tar.gz`. The package contains self-contained
binaries, so end users do not need the .NET SDK or runtime.

Extract the archive and run `install.sh` from the extracted directory as the
intended user. Installation requires an active systemd user session and places
the app under `~/.local/lib/opencampfire`, adds
`~/.local/bin/opencampfire`, and enables a systemd user service to start at
login. Existing `appsettings.json` values are preserved on reinstall.

Use `systemctl --user status opencampfire.service` to check the app and
`systemctl --user disable --now opencampfire.service` to stop and disable
automatic startup. The installed command is available as `opencampfire` when
`~/.local/bin` is on `PATH`.
