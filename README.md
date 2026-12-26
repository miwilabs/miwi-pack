# MIWI Pack

An experimental, offline lossless compressor for Windows x64. Pack handles one file at a time, up to **64,000,000 bytes**. It uses deterministic integer compression. No model, GPU or account is required.

## Install

[Download the Windows installer (0.2.0)](https://github.com/miwilabs/miwi-pack/raw/refs/heads/main/downloads/MIWI-Pack-0.2.0-x64.msi) · [SHA-256](downloads/SHA256SUMS.txt)

The preview MSI is **unsigned**. Windows may warn about an unknown publisher. Review the source and build it locally if you prefer. The MSI installs for the current user. Remove it through Windows Installed apps.

1. Launch MIWI Pack from Start or right-click a file in Explorer. Windows 11 may put the commands under **Show more options**.
2. Choose **Compress**, **Compress with password**, or **Restore**. Confirm in the app.
3. Look beside the original for a .mop or .mopx archive. Restoration adds .restored to the archive name. Rename the result as needed.

Keep your originals. Files can grow. Pack refuses existing output paths. It does not archive folders, permissions, timestamps or alternate streams. Use only trusted files. This is a research preview, without an independent security audit.

## Compression

Pulse uses independent groups, byte rANS, short dictionary references, a reversible 16-bit delta transform and temporal prediction for supported Y4M layouts. The desktop selects the slower Frame encoder for .avi files with detected repeating frame markers and falls back to Pulse when no markers are found. Always compare complete outputs, including headers. Very repetitive files can compress below one bit per input byte. That rate is input dependent.

The native tools operate on binary standard input and output. In **Command Prompt**, choose fresh paths because shell redirection truncates existing files.

    out\Pulse.exe < input.bin > archive.mop
    out\Restore.exe < archive.mop > restored.bin
    fc /b input.bin restored.bin

Check each exit status before continuing. Frame.exe accepts the same compression interface. The desktop provides password handling separately.

## Password protection

The desktop compresses before encryption. Protected files use the ASCII header MOPX0001, 16 random salt bytes, 16 random IV bytes, AES-256-CBC ciphertext with PKCS#7 padding, and a 32-byte HMAC-SHA256 over the preceding bytes. PBKDF2-HMAC-SHA256 with 600,000 iterations derives 64 bytes from the UTF-8 password. The first 32 bytes are the encryption key and the remainder are the MAC key. Authentication is checked before decryption. Keep the .mopx extension. The external filename and approximate size remain visible. Use a unique long passphrase. There is no password recovery. Ordinary .mop files are unencrypted.

## Build and test

Use Windows x64 with .NET Framework 4.8, PowerShell, MakeCab and Windows Installer. No additional compression libraries are needed.

    .\build.ps1
    .\test.ps1

The build verifies the pinned Z3R0 bootstrap hash and requires a byte-identical compiler self-build before compiling the codecs. Review the bootstrap before trusting it. The matching source is in tools/linklean.z0. The Windows shell uses .NET Framework for its forms and cryptography. The MSI is built from the files in out and has a fresh package identifier per build. The native codec is independent of the desktop.

## License

Apache-2.0. See [LICENSE](LICENSE).