# Disk Analyzer scanner

## Pipeline

The scanner runs outside the UI thread and traverses directories with an explicit stack.
It does not follow reparse points (including directory symbolic links), preventing cycles
and avoiding accidental traversal into mounted or linked trees.

For each regular file it reads metadata length and aggregates count and bytes by extension.
It also records direct file usage for each directory, then folds child totals into parents
from deepest to shallowest. This produces a complete directory hierarchy with direct and
recursive byte totals without rescanning the tree.

## Error policy

Recoverable I/O, access, and security exceptions are recorded per path and scanning continues.
The result stores at most 1,000 issue details while preserving the total error count.
Cancellation is checked between directory entries and before each directory.

## Folder usage map

The first treemap view shows up to 40 immediate child directories of the scanned root.
Tile area is proportional to each directory's recursive total bytes. Empty directories and
directories with zero-byte content are omitted from the map but remain in the directory
result. Selecting a folder for drill-down is a follow-up feature.

## Known limitations

- File sizes are logical lengths, not allocated on-disk cluster sizes.
- Hard links are counted once per encountered path and may therefore be double-counted.
- Reparse points are skipped rather than followed.
- Progress is reported after each directory is processed, not as a percentage because
  the total directory count is unknown until traversal completes.
- The first implementation does not persist scan results or support incremental rescans.
