# Disk Analyzer scanner

## Scan pipeline

The scanner runs outside the UI thread and traverses directories with an explicit stack.
It does not follow reparse points (including directory symbolic links and junctions),
preventing cycles and avoiding accidental traversal into mounted or linked trees. The
selected root is checked too; a root that is itself a reparse point is rejected rather
than traversed.

For each regular file it reads metadata length and aggregates count and bytes by extension.
It also records direct file usage for each directory, then folds child totals into parents
from deepest to shallowest. The scanner maintains a bounded min-heap and retains only the
100 largest files, avoiding an in-memory record for every file on large disks.

The scan is a best-effort observation, not a transactional filesystem snapshot. Files and
directories can change while traversal is running. Totals include entries whose metadata
was successfully observed; entries that disappear or become inaccessible are reported as
issues when the filesystem surfaces a recoverable error. A directory enumeration failure
does not discard entries already yielded from that directory, but entries not yet yielded
cannot be included.

## Folder navigation and file listing

The folder map and subfolder list navigate within the completed scan snapshot. The Up and
Root controls move through the scanned hierarchy without additional disk I/O. When a folder
is selected, its direct files are queried on demand. File results are paged at 100 entries
and can be sorted by name, size, or last-modified time in either direction. File listing
uses the live filesystem, so changes made after the scan can appear in the file list even
though the scan summary remains a snapshot.

The file Top 100 list can open Windows Explorer with the selected file highlighted.
Current-folder file actions include viewing metadata and moving a file to the Windows
Recycle Bin. The application asks for confirmation before requesting the recycle operation;
it never performs permanent deletion through this feature.

## Error policy

Recoverable I/O, access, and security exceptions are recorded per path and scanning continues.
The result stores at most 1,000 issue details while preserving the total error count. Each retained issue is classified as access denied, not found, security, I/O, or other based on its exception type. The Disk Analyzer presents the category, path, and exception message, with a category filter and deterministic category/path ordering. Filtering applies to the retained details only; the summary count remains the authoritative total when more than 1,000 issues occur.
Cancellation is checked between directory entries and before each directory. The selected
root must be a readable, non-reparse directory; failures validating the root abort the scan.

## Folder usage map

The treemap shows immediate child directories of the current folder. Tile area is proportional
to each directory's recursive total bytes. Empty directories and directories with zero-byte
content are omitted from the map but remain in the directory result.

## Known limitations

- File sizes are logical lengths, not allocated on-disk cluster sizes.
- Hard links are counted once per encountered path and may therefore be double-counted.
- Reparse points are skipped rather than followed.
- Progress is reported after each directory is processed, not as a percentage because
  the total directory count is unknown until traversal completes.
- Folder file listing queries direct children only; it does not recurse into subfolders.
- A folder with a very large number of direct files requires enumerating that folder's metadata
  before the requested page can be sorted and returned.
- File metadata is queried from the live filesystem and may differ from the completed scan snapshot.

## Duplicate file detection

Duplicate discovery is a separate, cancellable pass over the selected scan root. It skips
reparse points, first groups files by logical length, and computes SHA-256 only for sizes
represented by at least two files. Files are considered duplicates only when their SHA-256
content hashes match. Results are ordered by reclaimable bytes; one copy in each group is
excluded from the reclaimable-space estimate. The estimate uses logical file lengths and
does not guarantee the same amount of physical disk space will be returned.

Hashing opens files for asynchronous sequential reads and allows concurrent readers/deletion
to avoid unnecessarily locking files. Files that disappear, become inaccessible, or cannot
be read are counted as recoverable errors. Duplicate detection does not delete or modify
files. Reparse points are skipped, and hard links may still be represented as separate paths.

## File search

The live file search supports case-insensitive filename substring and extension filters,
inclusive minimum/maximum logical size, modified-date range, and optional recursive
traversal from the currently selected folder. Recursive traversal is iterative, checks
cancellation between entries, and skips reparse points to avoid cycles and unexpected
mount traversal. Results use the same sort and 100-entry paging controls as the current
folder listing. Search filters are validated before execution; sizes are entered in bytes
and dates use the current Windows locale's date parsing.

Search does not retain every matching file. It counts all matches but keeps only the
best `(pageIndex + 1) * pageSize` entries according to the requested sort order, then
returns the requested page. This bounds retained result memory for the common first-page
search while preserving the total match count and deterministic ordering. Requesting a
deep page increases the retention bound proportionally to that page index.
