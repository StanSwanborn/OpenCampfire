#!/usr/bin/env bash
set -euo pipefail

for command in dotnet uname tar; do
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
repository_root="$(cd -- "$script_directory/../.." && pwd)"
package_directory="$(mktemp -d)"
trap 'rm -rf -- "$package_directory"' EXIT

mkdir -p "$package_directory/app" "$package_directory/cli"

dotnet publish "$repository_root/src/OpenCampfire.App/OpenCampfire.App.csproj" \
    --configuration Release \
    --runtime "$runtime_id" \
    --self-contained true \
    --output "$package_directory/app"

dotnet publish "$repository_root/src/OpenCampfire.CLI/OpenCampfire.CLI.csproj" \
    --configuration Release \
    --runtime "$runtime_id" \
    --self-contained true \
    --output "$package_directory/cli"

cp "$script_directory/install.sh" "$package_directory/install.sh"
cp "$script_directory/opencampfire.service" "$package_directory/opencampfire.service"
printf '%s\n' "$runtime_id" > "$package_directory/runtime-id"
chmod +x "$package_directory/install.sh"

artifact_directory="$repository_root/artifacts"
mkdir -p "$artifact_directory"
archive_path="$artifact_directory/opencampfire-$runtime_id.tar.gz"
tar -czf "$archive_path" -C "$package_directory" .

printf 'Created Linux package: %s\n' "$archive_path"
