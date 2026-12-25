# GitHub releases / 独立发布

V2.0.0 同一标签对应两个游戏分支。每个分支单独验证三份运行文件，只有两个资源包的 SHA-256 完全相同时，才共用一个下载附件。GitHub 和工坊分别发布。

1. Match version, exact game commits and dependency versions against [release metadata](release-metadata.json). Validate both native packages, complete runtime logs, menu, combat, save and reload. Record multiplayer limitations separately.
2. Export the reviewed standalone sources into a clean checkout based on public `main`. Exclude private SDKs, user files, development probes and research history. Verify the Git blobs, run the [tests and builds](BUILDING.md), and check the bilingual [release notes](RELEASE_NOTES.txt).
3. On authorization, push the reviewed commit and its annotated version tag. Preserve existing tags. Verify CI for the exact commit.
4. Create a draft using the matching tag. Attach the two version-prefixed DLL/JSON pairs, shared PCK, `INSTALL-MAP.json`, `INSTALL.txt`, licensing notices, license texts and `SHA256SUMS.txt`. Each mapping must restore the three validated files byte for byte.
5. Check the draft body, sizes and digests. Publish a stable release, verify the latest link, download every asset and record the hashes in [release history](release-history.json). The game Beta build is one of the two supported targets of the same release.

Historical loader releases and earlier beta archives retain their own installation layouts. Use the instructions on their individual release pages. Some early tags contain only provenance records. The automatic source archives cannot be installed as game mods.
