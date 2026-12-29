#!/bin/bash

set -euo pipefail

repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

version="0.1.0"
output_directory="$repository_root/dist"
scrcpy_archive=""

scrcpy_version="5.2"
scrcpy_sha256="b5a13b73dd82d39dd2816b68e28c2f1ef8944d116b29b21b7f0ffd4cda174a9d"
dotnet_runtime_version="8.0.30"
dotnet_source="https://raw.githubusercontent.com/dotnet/runtime/v$dotnet_runtime_version"
dotnet_license_sha256="cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310"
dotnet_notices_sha256="97c1a7b3da6a4c6ad516448719f45114b41a4d4c5aa300a944476e2e4f5da438"

usage() {
    cat <<'EOF'
Create the self-contained DX Manager portable archive for Linux x86_64.
Run the test suites first; this script checks only the package.

Usage:
  scripts/Package-Linux-Release.sh [options]

Options:
  --version VERSION         Package version (default: 0.1.0)
  --output-dir DIRECTORY    Archive directory (default: ./dist)
  --scrcpy-archive FILE     Use an already downloaded official scrcpy archive
  -h, --help                Show this help
EOF
}

fail() {
    echo "Package-Linux-Release: $*" >&2
    exit 1
}

verify_sha256() {
    echo "$2  $1" | sha256sum --check --status ||
        fail "SHA-256 mismatch: $1"
}

download_verified() {
    curl --fail --location --retry 3 --silent --show-error "$1" --output "$2"
    verify_sha256 "$2" "$3"
}

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version|--output-dir|--scrcpy-archive)
            [[ $# -ge 2 ]] || fail "$1 requires a value"
            case "$1" in
                --version) version="$2" ;;
                --output-dir) output_directory="$2" ;;
                --scrcpy-archive) scrcpy_archive="$2" ;;
            esac
            shift 2
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            fail "unknown argument: $1"
            ;;
    esac
done

[[ "$(uname -s)-$(uname -m)" == "Linux-x86_64" ]] ||
    fail "this script must run on Linux x86_64"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+([.-][0-9A-Za-z.-]+)?$ ]] ||
    fail "version must look like 1.2.3 or 1.2.3-beta.1: $version"
for tool in dotnet curl sha256sum tar gzip; do
    command -v "$tool" >/dev/null || fail "required command not found: $tool"
done

mkdir -p "$output_directory"
output_directory="$(cd "$output_directory" && pwd)"
work_root="$(mktemp -d "${TMPDIR:-/tmp}/dx-manager-linux-package.XXXXXX")"
trap 'rm -rf -- "$work_root"' EXIT

publish() {
    local project="$1"
    local destination="$2"
    shift 2
    dotnet publish "$repository_root/$project" \
        --configuration Release \
        --runtime linux-x64 \
        --self-contained true \
        --output "$destination" \
        --nologo \
        -p:Version="$version" \
        -p:RuntimeFrameworkVersion="$dotnet_runtime_version" \
        -p:TreatWarningsAsErrors=true \
        -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -p:DebugType=None \
        "$@"
}

publish DexManager.Linux/DexManager.Linux.csproj "$work_root/main" \
    -p:CopyDevelopmentProxy=false
publish DexManager.AdbProxy.Mac/DexManager.AdbProxy.csproj "$work_root/proxy"

scrcpy_name="scrcpy-linux-x86_64-v$scrcpy_version"
if [[ -n "$scrcpy_archive" ]]; then
    verify_sha256 "$scrcpy_archive" "$scrcpy_sha256"
else
    scrcpy_archive="$work_root/$scrcpy_name.tar.gz"
    download_verified \
        "https://github.com/Genymobile/scrcpy/releases/download/v$scrcpy_version/$scrcpy_name.tar.gz" \
        "$scrcpy_archive" "$scrcpy_sha256"
fi
tar -xzf "$scrcpy_archive" -C "$work_root"

package_name="DX-Manager-v$version-linux-x64"
package_root="$work_root/package/$package_name"
mkdir -p "$package_root"/{config,docs,licenses,tools/adb-proxy,tools/scrcpy}

cp "$work_root/main/DXManager.Linux" "$package_root/"
cp "$work_root/proxy/DXMAdbProxy" "$package_root/tools/adb-proxy/"
cp "$work_root/$scrcpy_name"/* "$package_root/tools/scrcpy/"
cp "$repository_root/build/linux/PORTABLE_PACKAGE.txt" "$package_root/"
cp "$repository_root/LICENSE" "$package_root/"
cp "$repository_root/docs/LINUX_GUIDE.md" "$package_root/docs/"
cp "$repository_root/DexManager/config/README.txt" "$package_root/config/"
licenses="$repository_root/DexManager/licenses"
cp "$licenses/THIRD_PARTY_NOTICES_LINUX.md" "$package_root/licenses/THIRD_PARTY_NOTICES.md"
cp "$licenses"/{scrcpy,LGPL-2.1,SDL3,zlib,dav1d}-LICENSE.txt "$package_root/licenses/"
download_verified "$dotnet_source/LICENSE.TXT" \
    "$package_root/licenses/dotnet-LICENSE.txt" "$dotnet_license_sha256"
download_verified "$dotnet_source/THIRD-PARTY-NOTICES.TXT" \
    "$package_root/licenses/dotnet-THIRD-PARTY-NOTICES.txt" "$dotnet_notices_sha256"

find "$package_root" -type d -exec chmod 755 {} +
find "$package_root" -type f -exec chmod 644 {} +
chmod 755 "$package_root/DXManager.Linux" \
    "$package_root/tools/adb-proxy/DXMAdbProxy" \
    "$package_root/tools/scrcpy/"{adb,scrcpy}

source_date_epoch="${SOURCE_DATE_EPOCH:-$(git -C "$repository_root" log -1 --format=%ct)}"
archive="$work_root/$package_name.tar.gz"
tar --create --sort=name --owner=0 --group=0 --numeric-owner \
    --mtime="@$source_date_epoch" --directory "$work_root/package" "$package_name" |
    gzip -n > "$archive"

# Check the archive users will download, not the folder it was made from.
mkdir -p "$work_root/check/home"
tar -xzf "$archive" -C "$work_root/check"
checked="$work_root/check/$package_name"
export HOME="$work_root/check/home" DOTNET_BUNDLE_EXTRACT_BASE_DIR="$work_root/check/bundle"

expect() {
    local expected="$1"
    local output
    shift
    output="$("$@" 2>&1)" || fail "command failed: $*: $output"
    [[ "$output" == *"$expected"* ]] || fail "expected '$expected' from $*: $output"
}
expect "$version" "$checked/DXManager.Linux" --version
expect "$version" "$checked/tools/adb-proxy/DXMAdbProxy" --self-test
expect "scrcpy $scrcpy_version" "$checked/tools/scrcpy/scrcpy" --version
expect "Android Debug Bridge" "$checked/tools/scrcpy/adb" version

cp "$archive" "$output_directory/"
(cd "$output_directory" && sha256sum "$package_name.tar.gz" | tee "$package_name.tar.gz.sha256")
echo "Portable Linux package: $output_directory/$package_name.tar.gz"
