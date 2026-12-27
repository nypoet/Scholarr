#!/bin/bash
# Builds Scholarr for each image architecture and stages the files the Dockerfile copies:
#   _image/amd64/  and  _image/arm64/  (app + UI)
# Each backend build wipes _output, so each architecture is moved out before the next one.
set -euo pipefail

cd "$(dirname "$0")/.."

rm -rf _image
mkdir -p _image

for arch in amd64 arm64; do
  case "$arch" in
    amd64) rid=linux-x64 ;;
    arm64) rid=linux-arm64 ;;
  esac

  ./scripts/build.sh --backend -r "$rid" -f net6.0
  mv "_output/net6.0/$rid" "_image/$arch"

  # Same as the Linux package in scripts/build.sh: drop the Windows service helpers and Scholarr.Windows.
  # (Microsoft.Extensions.Hosting.WindowsServices.dll stays: the host loads it on every platform.)
  rm -rf _image/$arch/Scholarr.Windows.* _image/$arch/ServiceInstall* _image/$arch/ServiceUninstall*
done

./scripts/build.sh --frontend

for arch in amd64 arm64; do
  cp -r _output/UI "_image/$arch/UI"
done

echo "Staged: $(du -sh _image/amd64 | cut -f1) amd64, $(du -sh _image/arm64 | cut -f1) arm64"
