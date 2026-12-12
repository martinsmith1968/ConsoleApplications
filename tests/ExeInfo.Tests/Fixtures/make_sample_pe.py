"""
Builds sample.dll, the fixture the ExeInfo tests read.

System DLLs differ from machine to machine (and Windows update to Windows update), and a .NET build isn't
byte-for-byte repeatable, so the tests use a small hand built PE file instead - always the same bytes, with known contents:

  .text   one function (mov eax, 1 / ret), the entry point
  .rdata  imports  : KERNEL32.dll!ExitProcess, USER32.dll!MessageBoxA and USER32.dll ordinal 2000
          exports  : Alpha (ordinal 1), Beta (ordinal 2), Gamma (ordinal 3, forwarded to NTDLL.RtlGetVersion)
  .rsrc   a version resource (1.2.3.4, "Example Co" etc.) and a manifest

It is a valid PE32+ file but isn't meant to be loaded.

Usage:  python make_sample_pe.py [output path]      (default: sample.dll, next to this script)
The tests check the output byte for byte (via its hashes), so any change here means updating their snapshots.
"""
import os
import struct
import sys

FILE_ALIGN = 0x200
SECTION_ALIGN = 0x1000
IMAGE_BASE = 0x180000000
TIMESTAMP = 1600000000  # 2020-09-13 12:26:40 UTC


def align(value, to):
    return (value + to - 1) // to * to


def pad_to(data, to):
    return bytes(data) + b'\0' * (align(len(data), to) - len(data))


class Section:
    """Builds the contents of a section, tracking the RVA of everything added."""

    def __init__(self, rva):
        self.rva = rva
        self.data = bytearray()

    def here(self):
        return self.rva + len(self.data)

    def add(self, data, alignment=1):
        self.data += b'\0' * ((-len(self.data)) % alignment)
        at = self.here()
        self.data += data
        return at


def utf16(text):
    return (text + '\0').encode('utf-16-le')


# ---------------------------------------------------------------------------------------------------- .text

TEXT_RVA = 0x1000
text = bytes([0xB8, 0x01, 0x00, 0x00, 0x00, 0xC3])  # mov eax, 1 ; ret

# ---------------------------------------------------------------------------------------------------- .rdata

RDATA_RVA = 0x2000
rdata = Section(RDATA_RVA)


def hint_name(hint, name):
    entry = struct.pack('<H', hint) + name.encode('ascii') + b'\0'
    return entry + b'\0' * (len(entry) % 2)


exit_process = rdata.add(hint_name(0, 'ExitProcess'), 2)
message_box = rdata.add(hint_name(0, 'MessageBoxA'), 2)
kernel32_name = rdata.add(b'KERNEL32.dll\0')
user32_name = rdata.add(b'USER32.dll\0')

ORDINAL_FLAG = 0x8000000000000000
kernel32_thunks = [exit_process, 0]
user32_thunks = [message_box, ORDINAL_FLAG | 2000, 0]


def thunks(values):
    return b''.join(struct.pack('<Q', v) for v in values)


kernel32_ilt = rdata.add(thunks(kernel32_thunks), 8)
kernel32_iat = rdata.add(thunks(kernel32_thunks), 8)
user32_ilt = rdata.add(thunks(user32_thunks), 8)
user32_iat = rdata.add(thunks(user32_thunks), 8)

import_descriptors = rdata.here() + ((-rdata.here()) % 4)
imports = b''
imports += struct.pack('<5I', kernel32_ilt, 0, 0, kernel32_name, kernel32_iat)
imports += struct.pack('<5I', user32_ilt, 0, 0, user32_name, user32_iat)
imports += struct.pack('<5I', 0, 0, 0, 0, 0)
import_descriptors = rdata.add(imports, 4)
import_size = len(imports)

# The export directory, with its tables and strings, in one block (a forwarder is a string inside the export range)
export_start = rdata.here() + ((-rdata.here()) % 4)
export_block = Section(export_start)
EXPORT_HEADER_SIZE = 40
export_block.data += b'\0' * EXPORT_HEADER_SIZE

dll_name = export_block.add(b'sample.dll\0')
name_alpha = export_block.add(b'Alpha\0')
name_beta = export_block.add(b'Beta\0')
name_gamma = export_block.add(b'Gamma\0')
forwarder = export_block.add(b'NTDLL.RtlGetVersion\0')

functions = export_block.add(struct.pack('<3I', TEXT_RVA, TEXT_RVA + 2, forwarder), 4)
names = export_block.add(struct.pack('<3I', name_alpha, name_beta, name_gamma), 4)
ordinals = export_block.add(struct.pack('<3H', 0, 1, 2), 2)

export_block.data[0:EXPORT_HEADER_SIZE] = struct.pack(
    '<IIHHIIIIIII',
    0,                  # characteristics
    TIMESTAMP,
    0, 0,               # version
    dll_name,
    1,                  # ordinal base
    3,                  # number of functions
    3,                  # number of names
    functions,
    names,
    ordinals)
export_size = len(export_block.data)
rdata.add(bytes(export_block.data), 4)

# ---------------------------------------------------------------------------------------------------- .rsrc

RSRC_RVA = 0x3000


def version_block(key, value=b'', value_type=1, value_length=None, children=()):
    """A block of a VS_VERSIONINFO resource: header, key, then the value and the child blocks each on a 4 byte boundary."""
    body = bytearray(utf16(key))
    while (6 + len(body)) % 4:
        body += b'\0'
    body += value
    for child in children:
        while (6 + len(body)) % 4:
            body += b'\0'
        body += child
    length = 6 + len(body)
    return struct.pack('<HHH', length, len(value) if value_length is None else value_length, value_type) + bytes(body)


def string_block(key, text):
    return version_block(key, utf16(text), 1, len(text) + 1)


strings = [
    ('CompanyName', 'Example Co'),
    ('FileDescription', 'Sample DLL for the ExeInfo tests'),
    ('FileVersion', '1.2.3.4'),
    ('InternalName', 'sample'),
    ('LegalCopyright', 'Copyright (c) Example Co'),
    ('OriginalFilename', 'sample.dll'),
    ('ProductName', 'ExeInfo test fixtures'),
    ('ProductVersion', '1.2.3.4'),
]

fixed_file_info = struct.pack(
    '<13I',
    0xFEEF04BD, 0x00010000,
    0x00010002, 0x00030004,     # file version 1.2.3.4
    0x00010002, 0x00030004,     # product version 1.2.3.4
    0x3F, 0,                    # flags mask, flags
    0x00040004,                 # VOS_NT_WINDOWS32
    2,                          # VFT_DLL
    0, 0, 0)

version = version_block(
    'VS_VERSION_INFO', fixed_file_info, 0, 52,
    [
        version_block('StringFileInfo', b'', 1, 0, [
            version_block('040904B0', b'', 1, 0, [string_block(k, v) for k, v in strings])]),
        version_block('VarFileInfo', b'', 1, 0, [
            version_block('Translation', struct.pack('<HH', 0x0409, 0x04B0), 0, 4)]),
    ])

manifest = (
    b'<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\r\n'
    b'<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">\r\n'
    b'  <assemblyIdentity version="1.0.0.0" name="ExeInfo.Tests.Sample" type="win32"/>\r\n'
    b'</assembly>\r\n')

# type -> name -> language -> data. Directories are 16 bytes + 8 per entry; data entries are 16 bytes.
DIRECTORY, ENTRY = 16, 8
root_at = 0
name_dirs_at = root_at + DIRECTORY + 2 * ENTRY               # one per type, listing the names
lang_dirs_at = name_dirs_at + 2 * (DIRECTORY + ENTRY)        # one per name, listing the languages
data_entries_at = lang_dirs_at + 2 * (DIRECTORY + ENTRY)     # one per language
blobs_at = data_entries_at + 2 * 16


def directory(entries):
    return struct.pack('<IIHHHH', 0, 0, 0, 0, 0, len(entries)) + b''.join(struct.pack('<II', i, o) for i, o in entries)


SUBDIR = 0x80000000
rsrc = bytearray()
rsrc += directory([(16, SUBDIR | name_dirs_at), (24, SUBDIR | (name_dirs_at + DIRECTORY + ENTRY))])      # RT_VERSION, RT_MANIFEST
rsrc += directory([(1, SUBDIR | lang_dirs_at)])
rsrc += directory([(1, SUBDIR | (lang_dirs_at + DIRECTORY + ENTRY))])
rsrc += directory([(0x0409, data_entries_at)])
rsrc += directory([(0x0409, data_entries_at + 16)])
assert len(rsrc) == data_entries_at, (len(rsrc), data_entries_at)

version_at = blobs_at
manifest_at = align(version_at + len(version), 4)
rsrc += struct.pack('<IIII', RSRC_RVA + version_at, len(version), 1252, 0)
rsrc += struct.pack('<IIII', RSRC_RVA + manifest_at, len(manifest), 1252, 0)
rsrc += version
rsrc += b'\0' * (manifest_at - len(rsrc))
rsrc += manifest

# ---------------------------------------------------------------------------------------------------- the file

sections = [
    # name, rva, contents, characteristics
    (b'.text', TEXT_RVA, text, 0x60000020),    # code, execute, read
    (b'.rdata', RDATA_RVA, bytes(rdata.data), 0x40000040),   # initialised data, read
    (b'.rsrc', RSRC_RVA, bytes(rsrc), 0x40000040),
]

OPTIONAL_HEADER_SIZE = 112 + 16 * 8
pe_at = 0x40
headers_size = pe_at + 4 + 20 + OPTIONAL_HEADER_SIZE + 40 * len(sections)
size_of_headers = align(headers_size, FILE_ALIGN)

raw_at = size_of_headers
section_headers = b''
section_data = b''
for name, rva, contents, characteristics in sections:
    raw_size = align(len(contents), FILE_ALIGN)
    section_headers += struct.pack('<8sIIIIIIHHI', name, len(contents), rva, raw_size, raw_at, 0, 0, 0, 0, characteristics)
    section_data += pad_to(contents, FILE_ALIGN)
    raw_at += raw_size

size_of_image = align(RSRC_RVA + len(rsrc), SECTION_ALIGN)

data_directories = [(0, 0)] * 16
data_directories[0] = (export_start, export_size)
data_directories[1] = (import_descriptors, import_size)
data_directories[2] = (RSRC_RVA, len(rsrc))

optional = (
    struct.pack('<HBBIII', 0x20B, 14, 0, align(len(text), FILE_ALIGN), align(len(rdata.data), FILE_ALIGN) + align(len(rsrc), FILE_ALIGN), 0)
    + struct.pack('<II', TEXT_RVA, TEXT_RVA)
    + struct.pack('<Q', IMAGE_BASE)
    + struct.pack('<II', SECTION_ALIGN, FILE_ALIGN)
    + struct.pack('<6H', 6, 0, 0, 0, 6, 0)
    + struct.pack('<IIII', 0, size_of_image, size_of_headers, 0)
    + struct.pack('<HH', 3, 0x8160)
    + struct.pack('<QQQQ', 0x100000, 0x1000, 0x100000, 0x1000)
    + struct.pack('<II', 0, 16)
    + b''.join(struct.pack('<II', rva, size) for rva, size in data_directories))
assert len(optional) == OPTIONAL_HEADER_SIZE, len(optional)

coff = struct.pack('<HHIIIHH', 0x8664, len(sections), TIMESTAMP, 0, 0, OPTIONAL_HEADER_SIZE, 0x2022)  # executable, large address aware, DLL

dos = b'MZ' + b'\0' * (0x3C - 2) + struct.pack('<I', pe_at)
headers = pad_to(dos.ljust(pe_at, b'\0') + b'PE\0\0' + coff + optional + section_headers, FILE_ALIGN)

output = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sample.dll')
with open(output, 'wb') as f:
    f.write(headers + section_data)

print(f'wrote {output} ({len(headers + section_data)} bytes)')
