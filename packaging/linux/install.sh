#!/usr/bin/env bash
set -euo pipefail

if [[ "${EUID}" -eq 0 ]]; then
    printf 'Run this installer as your regular user, not as root.\n' >&2
    exit 1
fi

for command in systemctl uname install mktemp; do
    if ! command -v "$command" >/dev/null 2>&1; then
        printf 'Required command not found: %s\n' "$command" >&2
        exit 1
    fi
done

case "$(uname -m)" in
    x86_64)
        runtime_id="linux-x64"
        ;;
    aarch64|arm64)
        runtime_id="linux-arm64"
        ;;
    *)
        printf 'Unsupported Linux architecture: %s\n' "$(uname -m)" >&2
        exit 1
        ;;
esac

script_directory="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
if [[ ! -x "$script_directory/app/OpenCampfire.App" \
    || ! -x "$script_directory/cli/opencampfire" \
    || ! -f "$script_directory/runtime-id" ]]; then
    printf 'This installer must be run from an extracted OpenCampfire Linux package.\n' >&2
    exit 1
fi

if [[ "$(cat "$script_directory/runtime-id")" != "$runtime_id" ]]; then
    printf 'This package targets a different Linux architecture.\n' >&2
    exit 1
fi

install_root="$HOME/.local/lib/opencampfire"
bin_directory="$HOME/.local/bin"
unit_directory="$HOME/.config/systemd/user"
app_directory="$install_root/app"
cli_directory="$install_root/cli"
command_path="$bin_directory/opencampfire"

if [[ -e "$command_path" && ! -L "$command_path" ]]; then
    printf 'Refusing to replace existing non-symlink: %s\n' "$command_path" >&2
    exit 1
fi

mkdir -p "$bin_directory" "$unit_directory" "$app_directory" "$cli_directory"

preserved_settings=""
if [[ -f "$app_directory/appsettings.json" ]]; then
    preserved_settings="$(mktemp)"
    cp "$app_directory/appsettings.json" "$preserved_settings"
fi
trap 'if [[ -n "$preserved_settings" ]]; then rm -f -- "$preserved_settings"; fi' EXIT

if systemctl --user is-active --quiet opencampfire.service; then
    systemctl --user stop opencampfire.service
fi

cp -a "$script_directory/app/." "$app_directory/"
if [[ -n "$preserved_settings" ]]; then
    cp "$preserved_settings" "$app_directory/appsettings.json"
fi
cp -a "$script_directory/cli/." "$cli_directory/"
ln -sfn "$cli_directory/opencampfire" "$command_path"
install -m 0644 "$script_directory/opencampfire.service" \
    "$unit_directory/opencampfire.service"

systemctl --user daemon-reload
systemctl --user enable --now opencampfire.service

printf 'OpenCampfire is installed and enabled for your user session.\n'
printf 'Terminal command: %s/opencampfire\n' "$bin_directory"
printf 'Service status: systemctl --user status opencampfire.service\n'
