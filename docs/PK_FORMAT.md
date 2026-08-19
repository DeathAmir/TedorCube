# TedorBox `.pk` format

All integers are little-endian.

Header:

- 4 bytes: ASCII `TBPK`
- `Int32`: format version (`1`)
- `Int32`: entry count

Each entry:

- `UInt16`: UTF-8 path byte length
- path bytes, always `/` separated
- `Int32`: uncompressed byte length
- `Int32`: compressed byte length
- 32 bytes: SHA-256 of the uncompressed payload
- Brotli-compressed payload

The packer sorts paths ordinally before writing, so the archive is deterministic for identical input bytes. The reader rejects invalid magic/version, duplicate paths, unsafe lengths and SHA-256 mismatches.
