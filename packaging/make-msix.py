#!/usr/bin/env python3
"""Builds the MSIX of «Spuntly for Command Palette» on Linux (no Windows needed).

    python3 packaging/make-msix.py --publish <dotnet publish folder> --arch x64 \
        --version 1.0.0 --makemsix <path to makemsix> --out <folder> [--store-name NAME]  (default: the name reserved in Partner Center)

The package is not signed: the Microsoft Store signs it. Identity values come
from Partner Center › the product › Product identity (public data, not secrets).
"""
import argparse
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from xml.etree import ElementTree

HERE = os.path.dirname(os.path.abspath(__file__))
PUBLISHER = 'CN=03FEB8CA-61F2-4625-B0A1-6DD0AD8FE0C5'
PUBLISHER_DISPLAY_NAME = 'Federico Pezzin'
# Package/Identity/Name reserved in Partner Center (Store ID 9PP29J7P5DH3).
STORE_NAME = 'FedericoPezzin.SpuntlyforCommandPalette'
DISPLAY_NAME = 'Spuntly for Command Palette'
NEEDED = ['SpuntlyCommandPalette.exe', 'Microsoft.CommandPalette.Extensions.dll', 'Microsoft.CommandPalette.Extensions.winmd', 'Assets/Spuntly.png',
          'Assets/StoreLogo.png', 'Assets/Square44x44Logo.png', 'Assets/Square150x150Logo.png', 'Assets/Wide310x150Logo.png']


def store_version(v: str) -> str:
    parts = v.split('.')
    if len(parts) != 3 or not all(p.isdigit() for p in parts):
        sys.exit(f'version must be X.Y.Z, got {v}')
    return f'{v}.0'  # the Store wants the fourth number at 0


def manifest(name: str, version: str, arch: str) -> str:
    with open(os.path.join(HERE, 'AppxManifest.xml.in'), encoding='utf-8') as f:
        xml = f.read()
    for k, v in {'NAME': name, 'PUBLISHER': PUBLISHER, 'VERSION': version, 'ARCH': arch,
                 'DISPLAY_NAME': DISPLAY_NAME, 'PUBLISHER_DISPLAY_NAME': PUBLISHER_DISPLAY_NAME}.items():
        xml = xml.replace('{{' + k + '}}', v)
    if '{{' in xml:
        sys.exit('placeholder left in the manifest')
    ElementTree.fromstring(xml.encode('utf-8'))  # must be valid XML
    return xml


def main() -> None:
    p = argparse.ArgumentParser()
    p.add_argument('--publish', required=True)
    p.add_argument('--arch', required=True, choices=['x64', 'arm64'])
    p.add_argument('--version', required=True)
    p.add_argument('--makemsix', required=True)
    p.add_argument('--out', required=True)
    p.add_argument('--store-name', default=STORE_NAME)
    a = p.parse_args()

    for f in NEEDED:
        if not os.path.isfile(os.path.join(a.publish, f)):
            sys.exit(f'missing in the publish folder: {f}')
    os.makedirs(a.out, exist_ok=True)
    version = store_version(a.version)
    with tempfile.TemporaryDirectory() as stage:
        for f in NEEDED:
            os.makedirs(os.path.join(stage, os.path.dirname(f)), exist_ok=True)
            shutil.copy2(os.path.join(a.publish, f), os.path.join(stage, f))
        os.makedirs(os.path.join(stage, 'Public'))
        shutil.copy2(os.path.join(a.publish, 'Assets/Spuntly.png'), os.path.join(stage, 'Public', 'Spuntly.png'))
        with open(os.path.join(stage, 'AppxManifest.xml'), 'w', encoding='utf-8') as f:
            f.write(manifest(a.store_name, version, a.arch))
        out = os.path.join(a.out, f'SpuntlyCommandPalette_{version}_{a.arch}.msix')
        lib = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(a.makemsix))), 'lib')
        env = dict(os.environ, LD_LIBRARY_PATH=lib + ':' + os.environ.get('LD_LIBRARY_PATH', ''))
        if os.path.exists(out):
            os.remove(out)
        r = subprocess.run([a.makemsix, 'pack', '-d', stage, '-p', out], env=env)
        if r.returncode != 0:
            sys.exit(f'makemsix pack failed ({r.returncode})')
    # Check: the package holds every file and a block map.
    with zipfile.ZipFile(out) as z:
        names = set(z.namelist())
    for f in NEEDED + ['AppxManifest.xml', 'AppxBlockMap.xml', '[Content_Types].xml', 'Public/Spuntly.png']:
        if f not in names:
            sys.exit(f'{f} missing from {out}')
    print(out)


if __name__ == '__main__':
    main()
