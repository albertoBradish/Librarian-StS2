"""Compile a single native Librarian target for personal study. Never deploy."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('game', choices=['0.111.1', '0.115.0'])
    parser.add_argument('--pck', type=Path, help='Shared Librarian.pck from the matching GitHub release')
    args = parser.parse_args()
    game = args.game
    record = json.loads((ROOT / 'release-metadata.json').read_bytes())
    project = ROOT / 'src/Librarian.Mod'
    manifest = json.loads((project / 'Librarian.json').read_bytes())
    if manifest['version'] != record['version']:
        parser.error('Source and release versions differ')
    if args.pck:
        expected = next(r for r in record['artifacts_by_game'][game] if r['name'] == 'Librarian.pck')
        with args.pck.open('rb') as stream:
            if hashlib.file_digest(stream, 'sha256').hexdigest() != expected['sha256']:
                parser.error('Resource pack does not match this release')
    work = ROOT / '.research/build' / game
    work.mkdir(exist_ok=True, parents=True)
    subprocess.run(['dotnet', 'build', str(project / 'Librarian.csproj'), '-c', 'Release',
                    '-p:UseSharedCompilation=false', '-p:LibrarianGameVersion=' + game,
                    f'-p:OutputPath={work / "bin"}/', f'-p:BaseIntermediateOutputPath={work / "obj"}/'],
                   cwd=ROOT, check=True)
    out = work / ('Librarian' if args.pck else 'code-only')
    out.mkdir(exist_ok=True)
    manifest['min_game_version'] = game
    (out / 'Librarian.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', 'utf-8')
    shutil.copyfile(work / 'bin/Librarian.dll', out / 'Librarian.dll')
    if args.pck:
        shutil.copyfile(args.pck, out / 'Librarian.pck')
    print(out)


if __name__ == '__main__':
    main()
